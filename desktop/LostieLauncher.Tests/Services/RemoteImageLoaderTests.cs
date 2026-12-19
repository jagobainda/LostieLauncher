using LostieLauncher.Services;
using LostieLauncher.Utils;

namespace LostieLauncher.Tests.Services;

[Collection(AvaloniaCollection.Name)]
public class RemoteImageLoaderTests(AvaloniaApplicationFixture fixture) : IAsyncLifetime
{
    private static readonly Uri Logo = new("https://ericlostie-launcher.jagoba.dev/public/imgs/4.png");
    private static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    private readonly HttpClientFactoryStub _httpClientFactory = new();

    private FakeHttpMessageHandler Content => _httpClientFactory.HandlerFor("Content");

    public async ValueTask InitializeAsync() => await fixture.Dispatch(() => { });

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task LoadAsync_RequestedSeveralTimes_DownloadsTheImageOnce()
    {
        var response = new TaskCompletionSource<HttpResponseMessage?>();
        Content.RespondAsync((_, _) => response.Task);
        var sut = CreateSut();

        var whileDownloading = new[] { sut.LoadAsync(Logo), sut.LoadAsync(new Uri(Logo.AbsoluteUri)) };
        response.SetResult(Image(Png));
        var images = await Task.WhenAll(whileDownloading);
        var afterwards = await sut.LoadAsync(Logo);

        var image = images[0].ShouldNotBeNull();
        image.PixelSize.Width.ShouldBe(1);
        images[1].ShouldBeSameAs(image);
        afterwards.ShouldBeSameAs(image);
        Content.Requests.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("corrupt")]
    [InlineData("oversized")]
    [InlineData("timeout")]
    public async Task LoadAsync_WhenItFails_ReturnsNothingLogsItAndRetriesTheNextTime(string failure)
    {
        var entries = new List<string>();
        using var capture = Logs.Capture((_, message) => entries.Add(message));
        var fails = true;
        Content.Respond(_ => fails ? UnusableResponse(failure) : Image(Png));
        var sut = CreateSut();

        var failed = await sut.LoadAsync(Logo);
        fails = false;
        var retried = await sut.LoadAsync(Logo);

        failed.ShouldBeNull();
        retried.ShouldNotBeNull();
        Content.Requests.Count.ShouldBe(2);
        entries.ShouldHaveSingleItem();
    }

    private static HttpResponseMessage UnusableResponse(string failure) => failure switch
    {
        "missing" => new HttpResponseMessage(HttpStatusCode.NotFound),
        "corrupt" => Image([1, 2, 3]),
        "oversized" => Image([.. Png, .. new byte[10 * 1024 * 1024]]),
        _ => throw new TaskCanceledException(failure)
    };

    private static HttpResponseMessage Image(byte[] content) => new(HttpStatusCode.OK) { Content = new ByteArrayContent(content) };

    private RemoteImageLoader CreateSut() => new(_httpClientFactory);
}
