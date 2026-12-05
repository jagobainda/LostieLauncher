using System.Windows;
using System.Windows.Media.Imaging;

namespace LostieLauncher.Tests.Assets;

[Collection(WpfCollection.Name)]
public class AppIconTests
{
    public AppIconTests(WpfApplicationFixture _) { }

    [Fact]
    public void AppIcon_WhenLoadedAsApplicationResource_DecodesWithoutNetwork()
    {
        var uri = new Uri("/LostieLauncher;component/Assets/app.ico", UriKind.Relative);

        using var icon = Application.GetResourceStream(uri).Stream;
        var decoder = BitmapDecoder.Create(icon, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);

        decoder.Frames.ShouldNotBeEmpty();
    }
}
