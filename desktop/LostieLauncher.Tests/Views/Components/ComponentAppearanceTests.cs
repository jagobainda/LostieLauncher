using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using LostieLauncher.Controls;
using LostieLauncher.Models;
using LostieLauncher.Views.Components;

namespace LostieLauncher.Tests.Views.Components;

[Collection(AvaloniaCollection.Name)]
public class ComponentAppearanceTests(AvaloniaApplicationFixture fixture)
{
    public static readonly TheoryData<AppTheme> Themes = [.. Enum.GetValues<AppTheme>()];

    public static readonly TheoryData<Type, double> ExpectedHeights = new()
    {
        { typeof(NewsCardComponent), 146.45 },
        { typeof(FaqCardComponent), 158.78 },
        { typeof(NotificationCardComponent), 91.21 },
        { typeof(GameCardSkeleton), 122 },
        { typeof(NewsCardSkeleton), 120 },
        { typeof(NotificationCardSkeleton), 67 },
    };

    [Theory]
    [MemberData(nameof(Themes))]
    public Task Components_WithEveryTheme_ResolveTheirBrushesAndIcons(AppTheme theme) => fixture.Dispatch(() =>
    {
        TestData.SettingsViewModel();
        var components = new StackPanel();
        components.Children.AddRange(ExpectedHeights.Select(row => Create(row.Data.Item1)));
        components.Children.Add(new ContentStatusBanner { IsOfflineMode = true, IsOutOfDateWarningVisible = true });
        var window = ThemedWindow.Create(components, theme);
        window.Show();
        ISolidColorBrush Brush(string key) => (ISolidColorBrush)window.FindResource(key)!;
        IBrush?[] textBrushes = [Brush("SecondaryFgBrush"), Brush("SecondaryFgDimBrush"), Brush("PrimaryFgBrush")];

        var visuals = components.GetVisualDescendants().ToList();

        foreach (var component in components.Children.Cast<UserControl>())
            component.GetVisualDescendants().OfType<Border>().First().Background
                .ShouldBeSameAs(Brush(component is GameCardSkeleton ? "SecondaryBgBrush" : "OverlaySubtleBrush"));
        foreach (var text in visuals.OfType<TextBlock>())
        {
            textBrushes.ShouldContain(text.Foreground);
            foreach (var run in text.Inlines ?? []) textBrushes.ShouldContain(run.Foreground);
        }
        foreach (var icon in visuals.OfType<LauncherIcon>())
            (icon.Foreground, icon.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().Single().Data).ShouldSatisfyAllConditions(
                shown => shown.Foreground.ShouldNotBeNull(),
                shown => shown.Data.ShouldNotBeNull());
        visuals.OfType<LauncherIcon>().Count().ShouldBe(4);
        window.Close();
    });

    [Theory]
    [MemberData(nameof(ExpectedHeights))]
    public Task Component_WithItsContent_HasTheExpectedHeight(Type type, double height) => fixture.Dispatch(() =>
    {
        TestData.SettingsViewModel();
        var component = Create(type);
        var window = ThemedWindow.Create(new StackPanel { Width = 412, Children = { component } }, AppTheme.Volcarona);
        window.Show();

        component.Bounds.Height.ShouldBe(height, 0.02);
        window.Close();
    });

    [Fact]
    public Task Components_WithTextThatWraps_UseWrappingTextBlocks() => fixture.Dispatch(() =>
    {
        TestData.SettingsViewModel();
        var components = new StackPanel();
        components.Children.AddRange(ExpectedHeights.Select(row => Create(row.Data.Item1)));
        components.Children.Add(new ContentStatusBanner { IsOfflineMode = true, IsOutOfDateWarningVisible = true });
        var window = ThemedWindow.Create(components, AppTheme.Volcarona);
        window.Show();

        var wrapping = components.GetVisualDescendants().OfType<TextBlock>().Where(text => text.TextWrapping != TextWrapping.NoWrap).ToList();

        wrapping.Count.ShouldBe(8);
        wrapping.ShouldAllBe(text => text is WrappingTextBlock);
        window.Close();
    });

    [Theory]
    [InlineData(typeof(GameCardSkeleton), 4)]
    [InlineData(typeof(NewsCardSkeleton), 5)]
    [InlineData(typeof(NotificationCardSkeleton), 4)]
    public Task Skeleton_AnimatesAllItsBlocks(Type type, int blocks) => fixture.Dispatch(() =>
    {
        TestData.SettingsViewModel();
        var window = ThemedWindow.Create(Create(type), AppTheme.Volcarona);
        window.Show();

        var borders = window.GetVisualDescendants().OfType<Border>().Where(border => border.Background is ILinearGradientBrush).ToList();

        borders.Count.ShouldBe(blocks);
        borders.ShouldAllBe(border => border.Theme == window.FindResource("SkeletonBlockStyle"));
        window.Close();
    });

    [Fact]
    public Task GameCardSkeleton_InANarrowCard_ClipsItsTitleBeforeTheButton() => fixture.Dispatch(() =>
    {
        TestData.SettingsViewModel();
        var window = ThemedWindow.Create(new StackPanel { Width = 412, Children = { new GameCardSkeleton() } }, AppTheme.Volcarona);
        window.Show();

        var title = window.GetVisualDescendants().OfType<Border>().Single(border => border.Width == 180);
        var texts = title.GetVisualParent().ShouldBeOfType<StackPanel>();

        (title.Bounds.Width, texts.Bounds.Width, texts.ClipToBounds).ShouldBe((180, 128, true));
        window.Close();
    });

    internal static Control Create(Type type)
    {
        var component = (Control)Activator.CreateInstance(type)!;
        switch (component)
        {
            case NewsCardComponent news:
                (news.Title, news.Tag, news.Date) = ("Parche de traducción", "Guía", new DateTime(2026, 12, 5));
                news.Description = "Las instrucciones para instalar el parche de traducción están en https://lostie.example/guias/instalacion/parche-de-traduccion-completo-version-final y, si algo falla, escríbenos por Discord.";
                break;
            case FaqCardComponent faq:
                (faq.Question, faq.IsExpanded) = ("¿Cómo instalo un juego de la colección?", true);
                faq.Answer = "Pulsa en Descargar y espera. La descarga está en https://lostiefangames.blogspot.com/2026/12/pokemon-anil-descarga.html, y la instalación es automática. Más juegos en la web.";
                break;
            case NotificationCardComponent notification:
                (notification.Title, notification.Date) = ("Info del servidor", new DateTime(2026, 8, 5));
                notification.Message = "Mensaje de la notificación, que es bastante largo para ocupar más de una línea de la tarjeta.";
                break;
        }
        return component;
    }
}
