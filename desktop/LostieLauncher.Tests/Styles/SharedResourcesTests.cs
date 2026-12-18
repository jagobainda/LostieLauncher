using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using LostieLauncher.Controls;
using LostieLauncher.Converters;
using LostieLauncher.Models;

namespace LostieLauncher.Tests.Styles;

[Collection(AvaloniaCollection.Name)]
public class SharedResourcesTests(AvaloniaApplicationFixture fixture)
{
    public static readonly TheoryData<IconPack, string> UsedIcons = new()
    {
        { IconPack.Lucide, "ChevronDown" },
        { IconPack.Lucide, "CircleQuestionMark" },
        { IconPack.Lucide, "Cog" },
        { IconPack.Lucide, "Download" },
        { IconPack.Lucide, "House" },
        { IconPack.Lucide, "Minus" },
        { IconPack.Lucide, "Play" },
        { IconPack.Lucide, "RefreshCw" },
        { IconPack.Lucide, "Save" },
        { IconPack.Lucide, "Search" },
        { IconPack.Lucide, "SearchX" },
        { IconPack.Lucide, "X" },
        { IconPack.Material, "Alert" },
        { IconPack.Material, "ArrowRight" },
        { IconPack.Material, "BellOffOutline" },
        { IconPack.Material, "Check" },
        { IconPack.Material, "ClockOutline" },
        { IconPack.Material, "Close" },
        { IconPack.Material, "CloudAlertOutline" },
        { IconPack.Material, "CloudOffOutline" },
        { IconPack.Material, "DatabaseCheck" },
        { IconPack.Material, "Download" },
        { IconPack.Material, "Eject" },
        { IconPack.Material, "Eye" },
        { IconPack.Material, "EyeOff" },
        { IconPack.Material, "FolderDownload" },
        { IconPack.Material, "FolderOpen" },
        { IconPack.Material, "Gamepad" },
        { IconPack.Material, "GamepadVariantOutline" },
        { IconPack.Material, "Github" },
        { IconPack.Material, "Harddisk" },
        { IconPack.Material, "HelpCircleOutline" },
        { IconPack.Material, "Information" },
        { IconPack.Material, "Key" },
        { IconPack.Material, "KeyVariant" },
        { IconPack.Material, "Launch" },
        { IconPack.Material, "NewspaperVariantOutline" },
        { IconPack.Material, "OpenInNew" },
        { IconPack.Material, "Palette" },
        { IconPack.Material, "PartyPopper" },
        { IconPack.Material, "Pause" },
        { IconPack.Material, "Play" },
        { IconPack.Material, "Pokeball" },
        { IconPack.Material, "Refresh" },
        { IconPack.Material, "TagOutline" },
        { IconPack.Material, "Translate" },
        { IconPack.Material, "TrashCanOutline" },
        { IconPack.Material, "Update" },
        { IconPack.Material, "WindowClose" },
        { IconPack.Material, "WindowMinimize" },
        { IconPack.SimpleIcons, "GitHub" },
        { IconPack.SimpleIcons, "Twitch" },
        { IconPack.SimpleIcons, "X" },
        { IconPack.SimpleIcons, "YouTube" },
    };

    [Theory]
    [InlineData("SettingsComboBoxStyle", typeof(ComboBox))]
    [InlineData("SettingsComboBoxItemStyle", typeof(ComboBoxItem))]
    [InlineData("ModernScrollBarThumb", typeof(Avalonia.Controls.Primitives.Thumb))]
    [InlineData("ModernVerticalScrollBar", typeof(Avalonia.Controls.Primitives.ScrollBar))]
    [InlineData("GameTitleTextStyle", typeof(TextBlock))]
    [InlineData("TitleBarButtonStyle", typeof(Button))]
    [InlineData("CloseButtonStyle", typeof(Button))]
    [InlineData("AccentButtonStyle", typeof(Button))]
    [InlineData("SecondaryButtonStyle", typeof(Button))]
    [InlineData("DialogTextInputStyle", typeof(TextBox))]
    [InlineData("LinkButtonStyle", typeof(Button))]
    [InlineData("SectionDividerStyle", typeof(Border))]
    [InlineData("SkeletonBlockStyle", typeof(Border))]
    public Task ApplicationResources_WhenAStyleIsRequested_ResolveItsControlTheme(string key, Type targetType) => fixture.Dispatch(() =>
    {
        TestData.SettingsViewModel();

        var found = Application.Current!.TryGetResource(key, null, out var theme);

        found.ShouldBeTrue();
        theme.ShouldBeOfType<ControlTheme>().TargetType.ShouldBe(targetType);
    });

    [Theory]
    [InlineData("BooleanToVisibilityConverter", typeof(BoolToVisibilityConverter))]
    [InlineData("InverseBooleanToVisibilityConverter", typeof(BoolToVisibilityConverter))]
    [InlineData("StringToVisibilityConverter", typeof(StringToVisibilityConverter))]
    [InlineData("EnumDescriptionConverter", typeof(EnumDescriptionConverter))]
    public Task ApplicationResources_WhenAConverterIsRequested_ResolveIt(string key, Type converterType) => fixture.Dispatch(() =>
    {
        var found = Application.Current!.TryGetResource(key, null, out var converter);

        found.ShouldBeTrue();
        converter.ShouldBeOfType(converterType);
    });

    [Fact]
    public Task ApplicationResources_InverseBooleanToVisibilityConverter_IsInverted() => fixture.Dispatch(() =>
    {
        Application.Current!.TryGetResource("InverseBooleanToVisibilityConverter", null, out var converter);

        converter.ShouldBeOfType<BoolToVisibilityConverter>().Invert.ShouldBeTrue();
    });

    [Fact]
    public Task ApplicationResources_ScrollViewer_UsesTheLauncherThemeByDefault() => fixture.Dispatch(() =>
    {
        Application.Current!.TryGetResource(typeof(ScrollViewer), null, out var defaultTheme);
        Application.Current.TryGetResource("ModernVerticalScrollBar", null, out var scrollBarTheme);
        var scrollViewer = new ScrollViewer { Height = 100, Content = new Border { Height = 400 } };
        var window = CreateWindow(scrollViewer);
        window.Show();

        var scrollBar = scrollViewer.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.ScrollBar>().ShouldHaveSingleItem();

        scrollViewer.Theme.ShouldBeNull();
        defaultTheme.ShouldBeOfType<ControlTheme>().TargetType.ShouldBe(typeof(ScrollViewer));
        scrollBar.Theme.ShouldBeSameAs(scrollBarTheme);
        scrollBar.IsVisible.ShouldBeTrue();
        scrollBar.Bounds.Width.ShouldBe(8);
        window.Close();
    });

    [Fact]
    public Task ApplicationResources_ScrollViewerWithContentThatFits_HidesTheScrollBar() => fixture.Dispatch(() =>
    {
        var scrollViewer = new ScrollViewer { Height = 100, Content = new Border { Height = 50 } };
        var window = CreateWindow(scrollViewer);
        window.Show();

        var scrollBar = scrollViewer.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.ScrollBar>().ShouldHaveSingleItem();

        scrollBar.IsVisible.ShouldBeFalse();
        window.Close();
    });

    [Fact]
    public Task SharedStyles_WhenAppliedInAThemedWindow_LoadTheirTemplatesAndThemeBrushes() => fixture.Dispatch(() =>
    {
        var strings = TestData.SettingsViewModel().Strings;
        var divider = new Border { Theme = Theme("SectionDividerStyle") };
        var skeleton = new Border { Theme = Theme("SkeletonBlockStyle"), Height = 12 };
        var title = new TextBlock { Theme = Theme("GameTitleTextStyle"), Text = "Pokémon" };
        var accent = new Button { Theme = Theme("AccentButtonStyle"), Content = "OK" };
        var secondary = new Button { Theme = Theme("SecondaryButtonStyle"), Content = "Cancel" };
        var titleBar = new Button { Theme = Theme("TitleBarButtonStyle"), Content = "_" };
        var close = new Button { Theme = Theme("CloseButtonStyle"), Content = "X" };
        var link = new Button { Theme = Theme("LinkButtonStyle"), Content = "Link" };
        var input = new TextBox { Theme = Theme("DialogTextInputStyle"), Text = "C:\\Games" };
        var comboBox = new ComboBox
        {
            Theme = Theme("SettingsComboBoxStyle"),
            ItemContainerTheme = Theme("SettingsComboBoxItemStyle"),
            ItemsSource = new[] { "Español", "English" },
            SelectedIndex = 0
        };
        var window = CreateWindow(new StackPanel { Children = { divider, skeleton, title, accent, secondary, titleBar, close, link, input, comboBox } });
        window.Show();
        comboBox.IsDropDownOpen = true;

        var overlayLight = (ISolidColorBrush)window.FindResource("OverlayLightBrush")!;
        divider.Bounds.Height.ShouldBe(1);
        divider.Background.ShouldBeSameAs(overlayLight);
        skeleton.Background.ShouldBeAssignableTo<ILinearGradientBrush>();
        title.FontSize.ShouldBe(16);
        ToolTip.GetTip(title).ShouldBe("Pokémon");
        accent.GetVisualDescendants().OfType<Border>().First().Background.ShouldBeSameAs(window.FindResource("PrimaryFgBrush"));
        secondary.GetVisualDescendants().OfType<Border>().First().Background.ShouldBeSameAs(window.FindResource("OverlayMediumBrush"));
        ToolTip.GetTip(close).ShouldBe(strings.TooltipClose);
        Avalonia.Automation.AutomationProperties.GetName(close).ShouldBe(strings.TooltipClose);
        titleBar.Bounds.Size.ShouldBe(new Size(50, 50));
        link.Foreground.ShouldBeSameAs(window.FindResource("PrimaryFgBrush"));
        input.GetVisualDescendants().OfType<TextPresenter>().ShouldHaveSingleItem().Text.ShouldBe("C:\\Games");
        comboBox.GetVisualDescendants().OfType<ContentPresenter>().First().Content.ShouldBe("Español");
        comboBox.GetLogicalDescendants().OfType<ComboBoxItem>().Count().ShouldBe(2);
        comboBox.IsDropDownOpen = false;
        window.Close();
    });

    [Fact]
    public Task DialogTextInputStyle_WhenApplied_PaintsTheCaretInTheTextColorAndATranslucentSelectionUnderTheText() => fixture.Dispatch(() =>
    {
        var input = new TextBox { Theme = Theme("DialogTextInputStyle"), Text = "C:\\Games" };
        var window = CreateWindow(input);
        window.Show();

        var presenter = input.GetVisualDescendants().OfType<TextPresenter>().ShouldHaveSingleItem();

        presenter.CaretBrush.ShouldBeSameAs(window.FindResource("SecondaryFgBrush"));
        presenter.SelectionBrush.ShouldBeAssignableTo<ISolidColorBrush>()!.Color.ShouldBe(Color.FromArgb(0x66, 0x00, 0x78, 0xD7));
        presenter.SelectionForegroundBrush.ShouldBeNull();
        window.Close();
    });

    [Fact]
    public Task IconsDictionary_ContainsExactlyTheUsedIcons() => fixture.Dispatch(() =>
    {
        var icons = (ResourceDictionary)Avalonia.Markup.Xaml.AvaloniaXamlLoader.Load(new Uri("avares://LostieLauncher/Styles/Icons.axaml"));

        var keys = icons.Keys.Cast<string>().Order().ToList();

        keys.ShouldBe(UsedIcons.Select(row => $"Icon.{row.Data.Item1}.{row.Data.Item2}").Order().ToList());
    });

    [Theory]
    [MemberData(nameof(UsedIcons))]
    public Task LauncherIcon_ForEveryUsedIcon_ResolvesItsGeometry(IconPack pack, string kind) => fixture.Dispatch(() =>
    {
        var icon = new LauncherIcon { Pack = pack, Kind = kind };
        var window = CreateWindow(icon);
        window.Show();

        var geometry = icon.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().ShouldHaveSingleItem().Data;

        geometry.ShouldBeOfType<StreamGeometry>().ShouldBeSameAs(Application.Current!.FindResource($"Icon.{pack}.{kind}"));
        geometry.Bounds.Width.ShouldBeGreaterThan(0);
        geometry.Bounds.Height.ShouldBeGreaterThan(0);
        window.Close();
    });

    private static ControlTheme Theme(string key) => (ControlTheme)Application.Current!.FindResource(key)!;

    private static Window CreateWindow(Control content)
    {
        var window = new Window { Width = 400, Height = 600, Content = content };
        window.Resources.MergedDictionaries.Add(new ResourceInclude((Uri?)null) { Source = new Uri($"avares://LostieLauncher/Themes/{AppSettings.DefaultTheme}.axaml") });
        return window;
    }
}
