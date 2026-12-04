using LostieLauncher.Utils;
using System.Net.Http.Headers;

namespace LostieLauncher.Tests.Utils;

public sealed class AllowedHostRedirectHandlerTests
{
    private static readonly AllowedHosts FirstPartyHosts = new(["ericlostie-launcher.jagoba.dev", "cdn.jagoba.dev"]);

    private static HttpClient CreateClient(HttpMessageHandler innerHandler, int maxRedirects = AllowedHostRedirectHandler.DefaultMaxRedirects) =>
        new(new AllowedHostRedirectHandler(FirstPartyHosts, maxRedirects) { InnerHandler = innerHandler });

    [Fact]
    public async Task SendAsync_WhenInitialHostIsAllowedHttps_ReturnsResponse()
    {
        var inner = new FakeHttpMessageHandler().Respond(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using var client = CreateClient(inner);

        using var response = await client.GetAsync("https://ericlostie-launcher.jagoba.dev/games/listado.json");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        inner.Requests.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData("http://ericlostie-launcher.jagoba.dev/games/listado.json")]
    [InlineData("https://evil.example/games/listado.json")]
    [InlineData("https://user:pass@ericlostie-launcher.jagoba.dev/games/listado.json")]
    public async Task SendAsync_WhenInitialRequestIsDisallowed_ThrowsWithoutCallingInnerHandler(string url)
    {
        var inner = new FakeHttpMessageHandler().Respond(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using var client = CreateClient(inner);

        await Should.ThrowAsync<DisallowedUrlException>(() => client.GetAsync(url));

        inner.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task SendAsync_WhenRequestOrRedirectIsRejected_DoesNotLeakPathOrQueryInExceptionMessage()
    {
        const string secret = "SECR-1234-ABCD-5678-WXYZ";
        var inner = new FakeHttpMessageHandler().Respond(_ => Redirect(HttpStatusCode.Found, $"https://evil.example/{secret}/game.config?token={secret}"));
        using var client = CreateClient(inner);

        var initialError = await Should.ThrowAsync<DisallowedUrlException>(
            () => client.GetAsync($"https://evil.example/{secret}/game.config?token={secret}"));
        var redirectError = await Should.ThrowAsync<DisallowedUrlException>(
            () => client.GetAsync($"https://ericlostie-launcher.jagoba.dev/{secret}/game.config"));

        initialError.Message.ShouldNotContain(secret);
        redirectError.Message.ShouldNotContain(secret);
    }

    [Fact]
    public async Task SendAsync_WhenRedirectTargetIsAllowedRelativePath_FollowsRedirect()
    {
        var inner = new FakeHttpMessageHandler()
            .Respond(req => req.RequestUri!.AbsolutePath == "/old"
                ? Redirect(HttpStatusCode.MovedPermanently, "/new/file.zip")
                : new HttpResponseMessage(HttpStatusCode.OK));
        using var client = CreateClient(inner);

        using var response = await client.GetAsync("https://ericlostie-launcher.jagoba.dev/old");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        inner.Requests.Select(r => r.RequestUri!.AbsoluteUri).ShouldBe(
        [
            "https://ericlostie-launcher.jagoba.dev/old",
            "https://ericlostie-launcher.jagoba.dev/new/file.zip"
        ]);
    }

    [Fact]
    public async Task SendAsync_WhenRedirectCrossesAllowedHosts_FollowsPreservingRangeAndStrippingSensitiveHeaders()
    {
        var captured = new List<HttpRequestMessage>();
        var inner = new FakeHttpMessageHandler()
            .Respond(req =>
            {
                captured.Add(req);
                return req.RequestUri!.Host == "ericlostie-launcher.jagoba.dev"
                    ? Redirect(HttpStatusCode.Found, "https://cdn.jagoba.dev/games/demo.zip")
                    : new HttpResponseMessage(HttpStatusCode.PartialContent);
            });
        using var client = CreateClient(inner);
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://ericlostie-launcher.jagoba.dev/games/demo.zip");
        request.Headers.Host = "ericlostie-launcher.jagoba.dev";
        request.Headers.Range = new RangeHeaderValue(100, null);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "secret-token");
        request.Headers.ProxyAuthorization = new AuthenticationHeaderValue("Basic", "c2VjcmV0");
        request.Headers.Add("Cookie", "session=abc");
        request.Headers.UserAgent.ParseAdd("LostieLauncher/1.0");

        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.PartialContent);
        captured.Count.ShouldBe(2);
        var second = captured[1];
        second.RequestUri!.AbsoluteUri.ShouldBe("https://cdn.jagoba.dev/games/demo.zip");
        second.Headers.Range.ShouldBe(new RangeHeaderValue(100, null));
        second.Headers.UserAgent.ToString().ShouldBe("LostieLauncher/1.0");
        second.Headers.Host.ShouldBeNull();
        second.Headers.Authorization.ShouldBeNull();
        second.Headers.ProxyAuthorization.ShouldBeNull();
        second.Headers.Contains("Cookie").ShouldBeFalse();
    }

    [Fact]
    public async Task SendAsync_WhenRedirectStaysOnSameOrigin_PreservesCookieAndDropsStaleHost()
    {
        var captured = new List<HttpRequestMessage>();
        var inner = new FakeHttpMessageHandler()
            .Respond(req =>
            {
                captured.Add(req);
                return req.RequestUri!.AbsolutePath == "/a"
                    ? Redirect(HttpStatusCode.Found, "/b")
                    : new HttpResponseMessage(HttpStatusCode.OK);
            });
        using var client = CreateClient(inner);
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://cdn.jagoba.dev/a");
        request.Headers.Host = "cdn.jagoba.dev";
        request.Headers.Add("Cookie", "session=same-origin");

        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        captured.Count.ShouldBe(2);
        captured[1].Headers.Host.ShouldBeNull();
        captured[1].Headers.GetValues("Cookie").ShouldBe(["session=same-origin"]);
    }

    [Fact]
    public async Task SendAsync_WhenRedirectChainStaysWithinAllowlist_FollowsMultipleHops()
    {
        var inner = new FakeHttpMessageHandler()
            .Respond(req => req.RequestUri!.AbsolutePath switch
            {
                "/hop1" => Redirect(HttpStatusCode.MovedPermanently, "https://cdn.jagoba.dev/hop2"),
                "/hop2" => Redirect(HttpStatusCode.TemporaryRedirect, "https://ericlostie-launcher.jagoba.dev/final"),
                _ => new HttpResponseMessage(HttpStatusCode.OK)
            });
        using var client = CreateClient(inner);

        using var response = await client.GetAsync("https://ericlostie-launcher.jagoba.dev/hop1");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        inner.Requests.Count.ShouldBe(3);
    }

    [Theory]
    [InlineData(HttpStatusCode.MovedPermanently, "POST", "GET")]
    [InlineData(HttpStatusCode.Found, "POST", "GET")]
    [InlineData(HttpStatusCode.SeeOther, "POST", "GET")]
    [InlineData(HttpStatusCode.SeeOther, "HEAD", "HEAD")]
    [InlineData(HttpStatusCode.TemporaryRedirect, "POST", "POST")]
    [InlineData(HttpStatusCode.PermanentRedirect, "HEAD", "HEAD")]
    public async Task SendAsync_WhenFollowingRedirect_AppliesExpectedHttpMethod(HttpStatusCode statusCode, string initialMethod, string expectedMethod)
    {
        var methods = new List<string>();
        var inner = new FakeHttpMessageHandler()
            .Respond(req =>
            {
                methods.Add(req.Method.Method);
                return methods.Count == 1
                    ? Redirect(statusCode, "/next")
                    : new HttpResponseMessage(HttpStatusCode.OK);
            });
        using var client = CreateClient(inner);
        using var request = new HttpRequestMessage(new HttpMethod(initialMethod), "https://cdn.jagoba.dev/start");

        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        methods.ShouldBe([initialMethod, expectedMethod]);
    }

    [Fact]
    public async Task SendAsync_WhenRedirectHasNoLocationHeader_ReturnsResponseWithoutRedirecting()
    {
        var inner = new FakeHttpMessageHandler().Respond(_ => new HttpResponseMessage(HttpStatusCode.Found));
        using var client = CreateClient(inner);

        using var response = await client.GetAsync("https://cdn.jagoba.dev/start");

        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        inner.Requests.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData("https://evil.example/file.zip")]
    [InlineData("//evil.example/file.zip")]
    [InlineData("http://cdn.jagoba.dev/file.zip")]
    [InlineData("https://user@cdn.jagoba.dev/file.zip")]
    [InlineData("ftp://cdn.jagoba.dev/file.zip")]
    public async Task SendAsync_WhenRedirectTargetIsDisallowed_ThrowsWithoutFollowingAndDisposesResponse(string location)
    {
        var redirectResponse = new TrackedResponseMessage(HttpStatusCode.Found);
        redirectResponse.Headers.TryAddWithoutValidation("Location", location);
        var inner = new FakeHttpMessageHandler().Respond(_ => redirectResponse);
        using var client = CreateClient(inner);

        await Should.ThrowAsync<DisallowedUrlException>(
            () => client.GetAsync("https://ericlostie-launcher.jagoba.dev/games/demo.zip"));

        inner.Requests.Count.ShouldBe(1);
        redirectResponse.IsDisposed.ShouldBeTrue();
    }

    [Fact]
    public async Task SendAsync_WhenRedirectLoopExceedsMaxRedirects_ThrowsDisallowedUrlException()
    {
        var inner = new FakeHttpMessageHandler().Respond(_ => Redirect(HttpStatusCode.Found, "https://cdn.jagoba.dev/loop"));
        using var client = CreateClient(inner, maxRedirects: 2);

        await Should.ThrowAsync<DisallowedUrlException>(() => client.GetAsync("https://cdn.jagoba.dev/loop"));

        inner.Requests.Count.ShouldBe(3);
    }

    [Fact]
    public void Constructor_WhenMaxRedirectsIsNegative_ThrowsArgumentOutOfRangeException() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new AllowedHostRedirectHandler(FirstPartyHosts, maxRedirects: -1));

    private static HttpResponseMessage Redirect(HttpStatusCode statusCode, string location)
    {
        var response = new HttpResponseMessage(statusCode);
        response.Headers.TryAddWithoutValidation("Location", location);
        return response;
    }

    private sealed class TrackedResponseMessage(HttpStatusCode statusCode) : HttpResponseMessage(statusCode)
    {
        public bool IsDisposed { get; private set; }

        protected override void Dispose(bool disposing)
        {
            IsDisposed = true;
            base.Dispose(disposing);
        }
    }
}
