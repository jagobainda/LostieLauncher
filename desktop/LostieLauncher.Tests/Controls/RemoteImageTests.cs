using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using LostieLauncher.Controls;
using LostieLauncher.Services;

namespace LostieLauncher.Tests.Controls;

[Collection(AvaloniaCollection.Name)]
public class RemoteImageTests(AvaloniaApplicationFixture fixture)
{
    private static readonly Uri First = new("https://cdn.jagoba.dev/first.png");
    private static readonly Uri Second = new("https://cdn.jagoba.dev/second.png");

    private readonly IRemoteImageLoader _loader = Substitute.For<IRemoteImageLoader>();

    [Fact]
    public Task Uri_WhenTheImageLoads_ShowsIt() => DispatchWithLoader(() =>
    {
        using var bitmap = CreateBitmap();
        _loader.LoadAsync(First).Returns(Task.FromResult<Bitmap?>(bitmap));

        var image = new RemoteImage { Uri = First };

        image.Source.ShouldBe(bitmap);
        image.Uri = null;
        image.Source.ShouldBeNull();
    });

    [Fact]
    public Task Uri_WhenTheImageFails_LeavesTheSpaceEmpty() => DispatchWithLoader(() =>
    {
        _loader.LoadAsync(First).Returns(Task.FromResult<Bitmap?>(null));

        new RemoteImage { Uri = First }.Source.ShouldBeNull();
    });

    [Fact]
    public Task Uri_WhenChangedWhileLoading_IgnoresThePreviousImage() => DispatchWithLoader(() =>
    {
        using var firstBitmap = CreateBitmap();
        using var secondBitmap = CreateBitmap();
        var firstLoad = new TaskCompletionSource<Bitmap?>();
        _loader.LoadAsync(First).Returns(firstLoad.Task);
        _loader.LoadAsync(Second).Returns(Task.FromResult<Bitmap?>(secondBitmap));
        var image = new RemoteImage { Uri = First };

        image.Uri = Second;
        firstLoad.SetResult(firstBitmap);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        image.Source.ShouldBe(secondBitmap);
    });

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
