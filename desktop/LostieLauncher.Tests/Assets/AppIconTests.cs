using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace LostieLauncher.Tests.Assets;

[Collection(AvaloniaCollection.Name)]
public class AppIconTests(AvaloniaApplicationFixture fixture)
{
    [Fact]
    public Task AppIcon_WhenLoadedAsApplicationResource_DecodesWithoutNetwork() => fixture.Dispatch(() =>
    {
        using var icon = AssetLoader.Open(new Uri("avares://LostieLauncher/Assets/app.ico"));
        using var bitmap = new Bitmap(icon);

        bitmap.PixelSize.ShouldBe(new PixelSize(256, 256));
    });
}
