using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Styling;

namespace LostieLauncher.Tests.Styles;

[Collection(AvaloniaCollection.Name)]
public class DividerStyleTests(AvaloniaApplicationFixture fixture)
{
    [Fact]
    public Task SectionDividerStyle_WhenLoaded_DefinesDividerDimensionsAndThemeBrush() => fixture.Dispatch(() =>
    {
        var resources = (ResourceDictionary)AvaloniaXamlLoader.Load(new Uri("avares://LostieLauncher/Styles/DividerStyle.axaml"));
        var theme = (ControlTheme)resources["SectionDividerStyle"]!;

        var setters = theme.Setters.OfType<Setter>().ToDictionary(setter => setter.Property!, setter => setter.Value);

        theme.TargetType.ShouldBe(typeof(Border));
        setters[Layoutable.HeightProperty].ShouldBe(1d);
        setters[Layoutable.MarginProperty].ShouldBe(new Thickness(16, 0, 16, 0));
        setters[Border.BackgroundProperty].ShouldBeOfType<DynamicResourceExtension>().ResourceKey.ShouldBe("OverlayLightBrush");
    });
}
