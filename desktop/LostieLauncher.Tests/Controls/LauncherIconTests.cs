using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.VisualTree;
using LostieLauncher.Controls;
using LostieLauncher.Models;
using ShapePath = Avalonia.Controls.Shapes.Path;

namespace LostieLauncher.Tests.Controls;

[Collection(AvaloniaCollection.Name)]
public class LauncherIconTests(AvaloniaApplicationFixture fixture)
{
    [Fact]
    public Task LauncherIcon_ByDefault_MatchesPackIconDefaults() => fixture.Dispatch(() =>
    {
        var icon = new LauncherIcon();

        icon.Width.ShouldBe(16);
        icon.Height.ShouldBe(16);
        icon.HorizontalAlignment.ShouldBe(HorizontalAlignment.Left);
        icon.VerticalAlignment.ShouldBe(VerticalAlignment.Top);
        icon.Pack.ShouldBe(IconPack.Material);
        icon.Kind.ShouldBeNull();
    });

    [Fact]
    public Task LauncherIcon_InAWindow_StretchesTheGlyphUniformlyInsideItsBox() => fixture.Dispatch(() =>
    {
        var icon = new LauncherIcon { Pack = IconPack.Lucide, Kind = "House", Width = 22, Height = 22 };
        var window = CreateWindow(icon);
        window.Show();

        var viewbox = icon.GetVisualDescendants().OfType<Viewbox>().ShouldHaveSingleItem();
        var glyph = Glyph(icon);

        icon.Bounds.Size.ShouldBe(new Size(22, 22));
        viewbox.Stretch.ShouldBe(Stretch.Uniform);
        glyph.Stretch.ShouldBe(Stretch.Uniform);
        glyph.Data.ShouldBeSameAs(Application.Current!.FindResource("Icon.Lucide.House"));
        window.Close();
    });

    [Fact]
    public Task LauncherIcon_WhenKindOrPackChanges_SwapsTheGeometry() => fixture.Dispatch(() =>
    {
        var icon = new LauncherIcon { Pack = IconPack.Material, Kind = "Github" };
        var window = CreateWindow(icon);
        window.Show();
        var materialGitHub = Glyph(icon).Data;

        icon.Pack = IconPack.SimpleIcons;
        icon.Kind = "GitHub";
        var simpleIconsGitHub = Glyph(icon).Data;
        icon.Kind = null;

        materialGitHub.ShouldBeSameAs(Application.Current!.FindResource("Icon.Material.Github"));
        simpleIconsGitHub.ShouldBeSameAs(Application.Current!.FindResource("Icon.SimpleIcons.GitHub"));
        simpleIconsGitHub.ShouldNotBeSameAs(materialGitHub);
        Glyph(icon).Data.ShouldBeNull();
        window.Close();
    });

    [Fact]
    public Task LauncherIcon_Foreground_FillsTheGlyphAndInheritsFromTheParent() => fixture.Dispatch(() =>
    {
        var icon = new LauncherIcon { Kind = "Download" };
        var explicitIcon = new LauncherIcon { Kind = "Download", Foreground = Brushes.Red };
        var panel = new StackPanel { Children = { icon, explicitIcon } };
        TextElement.SetForeground(panel, Brushes.Blue);
        var window = CreateWindow(panel);
        window.Show();

        Glyph(icon).Fill.ShouldBeSameAs(Brushes.Blue);
        Glyph(explicitIcon).Fill.ShouldBeSameAs(Brushes.Red);
        window.Close();
    });

    private static ShapePath Glyph(LauncherIcon icon) => icon.GetVisualDescendants().OfType<ShapePath>().ShouldHaveSingleItem();

    private static Window CreateWindow(Control content)
    {
        var window = new Window { Width = 200, Height = 200, Content = content };
        window.Resources.MergedDictionaries.Add(new ResourceInclude((Uri?)null) { Source = new Uri($"avares://LostieLauncher/Themes/{AppSettings.DefaultTheme}.axaml") });
        return window;
    }
}
