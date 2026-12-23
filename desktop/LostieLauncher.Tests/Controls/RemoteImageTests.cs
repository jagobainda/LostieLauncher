using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using LostieLauncher.Controls;
using LostieLauncher.Services;

namespace LostieLauncher.Tests.Controls;

[Collection(AvaloniaCollection.Name)]
public class RemoteImageTests(AvaloniaApplicationFixture fixture)
{
    private const string FirstLogo = "/public/imgs/1.png";
    private const string SecondLogo = "/public/imgs/2.png";
    private static readonly Uri First = new("https://ericlostie-launcher.jagoba.dev/public/imgs/1.png");
    private static readonly Uri Second = new("https://ericlostie-launcher.jagoba.dev/public/imgs/2.png");

    private readonly IRemoteImageLoader _loader = Substitute.For<IRemoteImageLoader>();

    [Fact]
    public Task Logo_WhenTheImageLoads_ShowsIt() => DispatchWithLoader(() =>
    {
        using var bitmap = CreateBitmap();
        _loader.LoadAsync(First).Returns(Task.FromResult<Bitmap?>(bitmap));

        var image = new RemoteImage { Logo = FirstLogo };

        (image.Uri, image.Source).ShouldBe((First, bitmap));
        image.Logo = null;
        (image.Uri, image.Source).ShouldBe((null, null));
    });

    [Theory]
    [InlineData("https://evil.example/x.png")]
    [InlineData("https://ericlostie-launcher.jagoba.dev@evil.example/x.png")]
    [InlineData("https://ericlostie-launcher.jagoba.dev.evil.example/x.png")]
    [InlineData("https://ericlostie-launcher.jagoba.dev:8443/x.png")]
    [InlineData("https://user:pass@ericlostie-launcher.jagoba.dev/x.png")]
    [InlineData("http://ericlostie-launcher.jagoba.dev/x.png")]
    [InlineData("//evil.example/x.png")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public Task Logo_WhenItIsNotAnImageOfTheCdn_DownloadsNothingAndRemovesThePreviousOne(string? logo) => DispatchWithLoader(() =>
    {
        using var bitmap = CreateBitmap();
        _loader.LoadAsync(First).Returns(Task.FromResult<Bitmap?>(bitmap));
        var image = new RemoteImage { Logo = FirstLogo };
        _loader.ClearReceivedCalls();

        image.Logo = logo;

        (image.Uri, image.Source).ShouldBe((null, null));
        _loader.ReceivedCalls().ShouldBeEmpty();
    });

    [Fact]
    public Task Logo_WhenTheNewImageFails_DoesNotKeepThePreviousOne() => DispatchWithLoader(() =>
    {
        using var bitmap = CreateBitmap();
        _loader.LoadAsync(First).Returns(Task.FromResult<Bitmap?>(bitmap));
        _loader.LoadAsync(Second).Returns(Task.FromResult<Bitmap?>(null));
        var image = new RemoteImage { Logo = FirstLogo };

        image.Logo = SecondLogo;

        (image.Uri, image.Source).ShouldBe((Second, null));
    });

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public Task Logo_WhenChangedWhileLoading_OnlyShowsTheLastImage(bool firstFinishesFirst, bool secondLoads) => DispatchWithLoader(() =>
    {
        using var firstBitmap = CreateBitmap();
        using var secondBitmap = CreateBitmap();
        var firstLoad = new TaskCompletionSource<Bitmap?>();
        var secondLoad = new TaskCompletionSource<Bitmap?>();
        _loader.LoadAsync(First).Returns(firstLoad.Task);
        _loader.LoadAsync(Second).Returns(secondLoad.Task);
        var image = new RemoteImage { Logo = FirstLogo };
        image.Logo = SecondLogo;
        var expected = secondLoads ? secondBitmap : null;

        if (firstFinishesFirst) Finish(firstLoad, firstBitmap);
        image.Source.ShouldBeNull();
        Finish(secondLoad, expected);
        if (!firstFinishesFirst) Finish(firstLoad, firstBitmap);

        image.Source.ShouldBe(expected);
    });

    private static void Finish(TaskCompletionSource<Bitmap?> load, Bitmap? image)
    {
        load.SetResult(image);
        Dispatcher.UIThread.RunJobs();
    }

    private Task DispatchWithLoader(Action action) => fixture.Dispatch(() =>
    {
        Application.Current!.Resources[RemoteImage.LoaderResourceKey] = _loader;
        try
        {
            action();
        }
        finally
        {
            Application.Current.Resources.Remove(RemoteImage.LoaderResourceKey);
        }
    });

    private static WriteableBitmap CreateBitmap() => new(new PixelSize(1, 1), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
}
