using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.Utils;

namespace LostieLauncher.Tests.Services;

public class MinimumVersionServiceTests
{
    private const string MinimumVersionUrl = "https://example.test/installer/minimum-version.json";

    private readonly HttpClientFactoryStub _httpClientFactory = new();

    private FakeHttpMessageHandler Handler => _httpClientFactory.HandlerFor("Content");

    private MinimumVersionService CreateSut() => new(_httpClientFactory, new UpdateOptions("https://example.test/installer/", MinimumVersionUrl));

    [Fact]
    public async Task GetMinimumVersion_WhenPublished_ReturnsItFromTheConfiguredUrl()
    {
        Handler.RespondWithJson(MinimumVersionUrl, """{ "minimumVersion": "0.9.4" }""");

        var result = await CreateSut().GetMinimumVersionAsync();

        result.ShouldBe("0.9.4");
        Handler.Requests.ShouldHaveSingleItem().RequestUri.ShouldBe(new Uri(MinimumVersionUrl));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("<html></html>")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{ "minimumVersion": null }""")]
    [InlineData("""{ "minimumVersion": 94 }""")]
    [InlineData("""{ "minimumVersion": { "value": "0.9.4" } }""")]
    public async Task GetMinimumVersion_WhenPayloadHasNoUsableField_ReturnsNull(string json)
    {
        Handler.RespondWithJson(MinimumVersionUrl, json);

        var result = await CreateSut().GetMinimumVersionAsync();

        result.ShouldBeNull();
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task GetMinimumVersion_WhenRequestIsNotSuccessful_ReturnsNull(HttpStatusCode statusCode)
    {
        Handler.RespondWithStatus(MinimumVersionUrl, statusCode);

        var result = await CreateSut().GetMinimumVersionAsync();

        result.ShouldBeNull();
    }

    [Fact]
    public async Task GetMinimumVersion_WhenPayloadExceedsTheLimit_ReturnsNull()
    {
        var padding = new string(' ', 4 * 1024);
        Handler.RespondWithJson(MinimumVersionUrl, $$"""{ "minimumVersion": "0.9.4" }{{padding}}""");

        var result = await CreateSut().GetMinimumVersionAsync();

        result.ShouldBeNull();
    }

    [Fact]
    public async Task GetMinimumVersion_WhenRequestFailsTimesOutOrIsRedirectedElsewhere_ReturnsNull()
    {
        Exception[] failures = [new HttpRequestException("offline"), new TaskCanceledException("timeout"), new DisallowedUrlException("host")];

        foreach (var failure in failures)
        {
            Handler.DefaultResponder = _ => throw failure;

            var result = await CreateSut().GetMinimumVersionAsync();

            result.ShouldBeNull();
        }
    }
}
