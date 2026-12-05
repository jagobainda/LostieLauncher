using System.Windows;
using System.Windows.Controls;

namespace LostieLauncher.Tests.Styles;

[Collection(WpfCollection.Name)]
public class DividerStyleTests
{
    public DividerStyleTests(WpfApplicationFixture _) { }

    [Fact]
    public void SectionDividerStyle_WhenLoaded_DefinesDividerDimensionsAndThemeBrush()
    {
        var uri = new Uri("/LostieLauncher;component/Styles/DividerStyle.xaml", UriKind.Relative);
        var resources = (ResourceDictionary)Application.LoadComponent(uri);
        var style = (Style)resources["SectionDividerStyle"];

        var setters = style.Setters.OfType<Setter>().ToDictionary(setter => setter.Property, setter => setter.Value);

        style.TargetType.ShouldBe(typeof(Border));
        setters[FrameworkElement.HeightProperty].ShouldBe(1d);
        setters[FrameworkElement.MarginProperty].ShouldBe(new Thickness(16, 0, 16, 0));
        setters[Border.BackgroundProperty].ShouldBeOfType<DynamicResourceExtension>().ResourceKey.ShouldBe("OverlayLightBrush");
    }
}
