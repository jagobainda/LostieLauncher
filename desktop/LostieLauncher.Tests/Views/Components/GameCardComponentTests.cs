using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LostieLauncher.Controls;
using LostieLauncher.Models;
using LostieLauncher.Views.Components;

namespace LostieLauncher.Tests.Views.Components;

[Collection(AvaloniaCollection.Name)]
public class GameCardComponentTests(AvaloniaApplicationFixture fixture)
{
    [Theory]
    [InlineData(GameDownloadStatus.Available)]
    [InlineData(GameDownloadStatus.Downloading)]
    [InlineData(GameDownloadStatus.Paused)]
    [InlineData(GameDownloadStatus.Extracting)]
    [InlineData(GameDownloadStatus.VerifyingIntegrity)]
    [InlineData(GameDownloadStatus.Downloaded)]
    [InlineData(GameDownloadStatus.UpdateAvailable)]
    public Task LibraryCard_InEachStatus_ShowsTheButtonsAndTextsOfWpf(GameDownloadStatus status) => fixture.Dispatch(() =>
    {
        var strings = TestData.SettingsViewModel().Strings;
        var card = LibraryCard(status);
        var window = Show(card);
        string[] buttons = status switch
        {
            GameDownloadStatus.Available => [strings.BtnDownload],
            GameDownloadStatus.Downloading => [strings.BtnPause, strings.BtnCancel],
            GameDownloadStatus.Paused => [strings.BtnResume, strings.BtnCancel],
            GameDownloadStatus.Extracting or GameDownloadStatus.VerifyingIntegrity => [strings.BtnCancel],
            GameDownloadStatus.Downloaded => [strings.BtnDownloaded],
            _ => [strings.BtnUpdate]
        };
        string[] progress = status switch
        {
            GameDownloadStatus.Downloading => ["43%", "3 min", "12 MB/s"],
            GameDownloadStatus.Paused => ["43%"],
            GameDownloadStatus.Extracting => ["43%", strings.StatusExtracting],
            GameDownloadStatus.VerifyingIntegrity => [strings.StatusVerifying],
            _ => []
        };

        VisibleButtons(card).Select(AutomationProperties.GetName).ShouldBe(buttons);
        VisibleTexts(card).ShouldBe(["Anil", "1 GB", "v2", .. progress, .. buttons.Except([strings.BtnCancel])]);
        VisibleButtons(card).Single(button => AutomationProperties.GetName(button) == buttons[0]).IsEffectivelyEnabled.ShouldBe(status != GameDownloadStatus.Downloaded);
        window.Close();
    });

    [Theory]
    [InlineData(false, false, false, false, true)]
    [InlineData(true, false, false, false, false)]
    [InlineData(false, true, false, false, false)]
    [InlineData(false, false, true, false, false)]
    [InlineData(false, false, true, true, true)]
    [InlineData(false, false, false, true, true)]
    public Task PlayButton_WhenUpdatingLaunchingOrOutdated_IsDisabledLikeWpf(bool isUpdating, bool isLaunching, bool hasUpdate, bool isSpecialVersion, bool enabled) => fixture.Dispatch(() =>
    {
        var strings = TestData.SettingsViewModel().Strings;
        var card = GamesCard();
        (card.IsUpdating, card.IsLaunching, card.HasUpdate, card.IsSpecialVersion) = (isUpdating, isLaunching, hasUpdate, isSpecialVersion);
        var window = Show(card);

        var play = Button(card, strings.BtnPlay);

        (play.IsEffectivelyEnabled, play.Opacity).ShouldBe((enabled, enabled ? 1 : 0.5));
        window.Close();
    });

    [Theory]
    [InlineData(false, false, true, false)]
    [InlineData(true, true, false, true)]
    public Task GamesCard_WithItsFlags_ShowsAndEnablesTheSecondaryButtonsLikeWpf(bool hasUpdate, bool hasHelpFolder, bool canSwitch, bool isUpdating) => fixture.Dispatch(() =>
    {
        var strings = TestData.SettingsViewModel().Strings;
        var card = GamesCard();
        (card.HasUpdate, card.HasHelpFolder, card.CanSwitchSpecialVersion, card.IsUpdating) = (hasUpdate, hasHelpFolder, canSwitch, isUpdating);
        var window = Show(card);
        List<string> expected = [strings.BtnPlay];
        if (hasUpdate) expected.Add(strings.BtnUpdate);
        if (hasHelpFolder) expected.Add(strings.TooltipOpenHelp);
        expected.AddRange([strings.TooltipSwitchSpecialVersion, strings.TooltipOpenFolder, strings.TooltipUninstall]);

        VisibleButtons(card).Select(AutomationProperties.GetName).ShouldBe(expected);
        State(Button(card, strings.TooltipSwitchSpecialVersion)).ShouldBe((canSwitch, canSwitch ? 1 : 0.5));
        State(Button(card, strings.TooltipOpenFolder)).ShouldBe((!isUpdating, 1));
        State(Button(card, strings.TooltipUninstall)).ShouldBe((!isUpdating, isUpdating ? 0.5 : 1));
        if (hasUpdate) State(Button(card, strings.BtnUpdate)).ShouldBe((!isUpdating, isUpdating ? 0.5 : 1));
        window.Close();
    });

    [Fact]
    public Task GamesCard_WhileLaunching_ShowsTheIndeterminateBarAndTheVerifyingText() => fixture.Dispatch(() =>
    {
        var strings = TestData.SettingsViewModel().Strings;
        var card = GamesCard();
        card.IsLaunching = true;
        var window = Show(card);

        var bar = card.GetVisualDescendants().OfType<LauncherProgressBar>().Single();

        (bar.IsEffectivelyVisible, bar.IsIndeterminate).ShouldBe((true, true));
        VisibleTexts(card).ShouldBe(["Anil", "v1", "2 h", strings.StatusVerifying, strings.BtnPlay]);
        window.Close();
    });

    [Fact]
    public Task LibraryCard_WhileDownloading_FillsTheBarUpToTheProgress() => fixture.Dispatch(() =>
    {
        TestData.SettingsViewModel();
        var card = LibraryCard(GameDownloadStatus.Downloading);
        var window = Show(card);

        var bar = card.GetVisualDescendants().OfType<LauncherProgressBar>().Single();
        var parts = bar.GetVisualDescendants().OfType<Border>().ToList();

        parts.Select(part => part.Name).ShouldBe([null, "PART_Indicator", "PART_GlowRect"]);
        parts[1].Bounds.Width.ShouldBe(bar.Bounds.Width * 0.426, 0.01);
        parts[2].IsEffectivelyVisible.ShouldBeFalse();
        window.Close();
    });

    [Fact]
    public Task GamesCard_WhileLaunching_SweepsTheGlowAcrossTheBar() => DispatchAsync(async () =>
    {
        TestData.SettingsViewModel();
        var card = GamesCard();
        var window = Show(card);

        card.IsLaunching = true;
        await Task.Delay(300);
        var bar = card.GetVisualDescendants().OfType<LauncherProgressBar>().Single();
        var glow = bar.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "PART_GlowRect");
        var sweeping = (glow.IsEffectivelyVisible, ((TranslateTransform)glow.RenderTransform!).X);
        card.IsLaunching = false;

        sweeping.IsEffectivelyVisible.ShouldBeTrue();
        sweeping.X.ShouldBeInRange(20, 80);
        (glow.IsEffectivelyVisible, ((TranslateTransform)glow.RenderTransform!).X).ShouldBe((false, 0));
        window.Close();
    });

    [Fact]
    public Task GamesCard_WithASpecialVersion_ShowsItsTypeAndTheUpdate() => fixture.Dispatch(() =>
    {
        var strings = TestData.SettingsViewModel().Strings;
        var card = GamesCard();
        (card.Tipo, card.IsSpecialVersion, card.HasUpdate) = ("Beta", true, true);
        var window = Show(card);

        VisibleTexts(card).ShouldBe(["Anil", "v1", "Beta", "v2", "2 h", strings.BtnPlay, strings.BtnUpdate]);
        card.GetVisualDescendants().OfType<LauncherIcon>().Where(icon => icon.IsEffectivelyVisible).Select(icon => icon.Kind)
            .ShouldBe(["Pokeball", "TagOutline", "ArrowRight", "ClockOutline", "Play", "Update", "KeyVariant", "FolderOpen", "TrashCanOutline", null]);
        window.Close();
    });

    [Fact]
    public Task Buttons_WithIconsOrLabels_KeepTheirAccessibleNames() => fixture.Dispatch(() =>
    {
        TestData.SettingsViewModel();
        var card = GamesCard();
        card.HasUpdate = card.HasHelpFolder = true;
        var window = Show(card);

        foreach (var button in VisibleButtons(card))
        {
            var label = button.GetVisualDescendants().OfType<TextBlock>().SingleOrDefault();
            AutomationProperties.GetName(button).ShouldNotBeNullOrEmpty();
            AutomationProperties.GetName(button).ShouldBe(label is null ? ToolTip.GetTip(button) as string : label.Text);
        }
        window.Close();
    });

    [Fact]
    public Task DownloadArgs_WhenTheGameChanges_FollowsItsIdVersionAndPath() => fixture.Dispatch(() =>
    {
        var card = new GameCardComponent();
        var initial = card.DownloadArgs;

        (card.GameId, card.LatestVersion, card.RutaRelativa) = ("anil", "v2", "/anil.zip");

        initial.ShouldBe(new GameDownloadArgs(string.Empty, string.Empty, string.Empty));
        card.DownloadArgs.ShouldBe(new GameDownloadArgs("anil", "v2", "/anil.zip"));
    });

    [Fact]
    public Task Logo_WithoutAValidPath_ShowsTheFallbackIcon() => fixture.Dispatch(() =>
    {
        TestData.SettingsViewModel();
        var card = LibraryCard(GameDownloadStatus.Available);
        card.GameLogo = "https://evil.example/logo.png";
        var window = Show(card);

        var image = card.GetVisualDescendants().OfType<RemoteImage>().Single();
        var fallback = card.GetVisualDescendants().OfType<LauncherIcon>().First();

        (image.Logo, image.Uri, fallback.Kind, fallback.IsEffectivelyVisible).ShouldBe(("https://evil.example/logo.png", null, "Pokeball", true));
        window.Close();
    });

    [Fact]
    public Task DownloadStatus_OnACardThatIsNotLoaded_DoesNotTakeItOver() => fixture.Dispatch(() =>
    {
        var card = LibraryCard(GameDownloadStatus.Available);

        card.DownloadStatus = GameDownloadStatus.Downloading;

        Part<Control>(card, "CardContent").IsEnabled.ShouldBeTrue();
    });

    [Fact]
    public Task DownloadStatus_WhenTheDownloadStarts_TakesTheCardOverAndGivesItBackAfterTheHold() => DispatchAsync(async () =>
    {
        TestData.SettingsViewModel();
        var card = LibraryCard(GameDownloadStatus.Available);
        var window = Show(card);
        var content = Part<Control>(card, "CardContent");
        var panel = Part<Control>(card, "TakeoverPanel");
        var glyph = Part<LauncherIcon>(card, "TakeoverGlyph");

        card.DownloadStatus = GameDownloadStatus.Downloading;
        await Task.Delay(600);
        var takenOver = (content.IsEnabled, content.Opacity, panel.Opacity, glyph.Kind, Part<Control>(card, "TakeoverLabel").IsVisible);
        await Task.Delay(1300);

        takenOver.ShouldBe((false, 0, 1, "Download", false));
        (content.IsEnabled, content.Opacity, panel.Opacity).ShouldBe((true, 1, 0));
        window.Close();
    });

    [Fact]
    public Task IsUninstalling_WhileTrue_EjectsTheGameAndThenRestoresTheCard() => DispatchAsync(async () =>
    {
        TestData.SettingsViewModel();
        var card = GamesCard();
        var window = Show(card);
        var glyph = Part<LauncherIcon>(card, "TakeoverGlyph");

        card.IsUninstalling = true;
        await Task.Delay(450);
        var ejecting = (glyph.Kind, glyph.Classes.Contains("ejecting"), Part<Control>(card, "TakeoverLabel").IsVisible, Translation(glyph));
        card.IsUninstalling = false;
        await Task.Delay(400);

        ejecting.Kind.ShouldBe("Eject");
        (ejecting.Item2, ejecting.IsVisible).ShouldBe((true, true));
        ejecting.Item4.ShouldBeInRange(-16, -1);
        (glyph.Classes.Contains("ejecting"), Translation(glyph), Part<Control>(card, "CardContent").Opacity).ShouldBe((false, 0, 1));
        window.Close();
    });

    [Fact]
    public Task IsDeparting_WhenSet_FadesTheCardOutAfterTheEjectLoop() => DispatchAsync(async () =>
    {
        TestData.SettingsViewModel();
        var card = GamesCard();
        var window = Show(card);

        card.IsDeparting = true;
        await Task.Delay(700);
        var waiting = card.Opacity;
        await Task.Delay(700);

        waiting.ShouldBe(1);
        card.Opacity.ShouldBe(0);
        window.Close();
    });

    [Fact]
    public Task Pulse_WhileDownloading_RunsForThreeSecondsAndHoldsItsLastValueUntilTheDownloadStops() => DispatchAsync(async () =>
    {
        TestData.SettingsViewModel();
        var card = LibraryCard(GameDownloadStatus.Paused);
        var window = Show(card);
        var pulse = Part<Border>(card, "PulseBorder");

        card.DownloadStatus = GameDownloadStatus.Downloading;
        await Task.Delay(400);
        var running = pulse.Opacity;
        await Task.Delay(3000);
        var held = pulse.Opacity;
        card.DownloadStatus = GameDownloadStatus.Paused;

        running.ShouldBeInRange(0.31, 0.99);
        held.ShouldBe(0.3 + 0.7 * (1 - Math.Cos(Math.PI / 4)) / 2, 1e-9);
        pulse.Opacity.ShouldBe(0);
        window.Close();
    });

    [Theory]
    [MemberData(nameof(ComponentAppearanceTests.Themes), MemberType = typeof(ComponentAppearanceTests))]
    public Task Cards_WithEveryTheme_ResolveTheirBrushesAndIcons(AppTheme theme) => fixture.Dispatch(() =>
    {
        TestData.SettingsViewModel();
        var games = GamesCard();
        (games.Tipo, games.HasUpdate, games.HasHelpFolder, games.IsLaunching) = ("Beta", true, true, true);
        var cards = new StackPanel { Width = 860, Children = { LibraryCard(GameDownloadStatus.Downloading), games } };
        var window = ThemedWindow.Create(cards, theme);
        window.Width = 900;
        window.Show();
        IBrush Brush(string key) => (IBrush)window.FindResource(key)!;

        var visuals = cards.GetVisualDescendants().ToList();

        foreach (var card in cards.Children.Cast<GameCardComponent>())
            card.GetVisualDescendants().OfType<Border>().First().Background.ShouldBeSameAs(Brush("SecondaryBgBrush"));
        visuals.OfType<TextBlock>().ShouldAllBe(text => text.Foreground != null);
        foreach (var icon in visuals.OfType<LauncherIcon>().Where(icon => icon.Kind != null))
            (icon.Foreground, icon.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().Single().Data).ShouldSatisfyAllConditions(
                shown => shown.Foreground.ShouldNotBeNull(),
                shown => shown.Data.ShouldNotBeNull());
        visuals.OfType<LauncherIcon>().Count(icon => icon.Kind != null).ShouldBe(22);
        window.Close();
    });

    [Theory]
    [InlineData(GameCardMode.Library, false, false, 122)]
    [InlineData(GameCardMode.Games, false, false, 122)]
    [InlineData(GameCardMode.Games, true, false, 134.83)]
    [InlineData(GameCardMode.Games, true, true, 136.17)]
    public Task Card_HasTheHeightOfWpf(GameCardMode mode, bool isLaunching, bool hasType, double height) => fixture.Dispatch(() =>
    {
        TestData.SettingsViewModel();
        var card = mode == GameCardMode.Library ? LibraryCard(GameDownloadStatus.Downloading) : GamesCard();
        card.IsLaunching = isLaunching;
        card.Tipo = hasType ? "Beta" : string.Empty;
        var window = Show(card);

        card.Bounds.Height.ShouldBe(height, 0.02);
        window.Close();
    });

    private static GameCardComponent LibraryCard(GameDownloadStatus status) => new()
    {
        CardMode = GameCardMode.Library,
        GameTitle = "Anil",
        GameSize = "1 GB",
        LatestVersion = "v2",
        DownloadStatus = status,
        DownloadProgress = 42.6,
        DownloadRemainingText = "3 min",
        DownloadSpeedText = "12 MB/s"
    };

    private static GameCardComponent GamesCard() => new()
    {
        CardMode = GameCardMode.Games,
        GameTitle = "Anil",
        InstalledVersion = "v1",
        UpdateVersion = "v2",
        PlaytimeText = "2 h",
        DownloadStatus = GameDownloadStatus.Downloaded
    };

    private static Window Show(GameCardComponent card)
    {
        var window = ThemedWindow.Create(new StackPanel { Width = 860, Children = { card } }, AppTheme.Volcarona);
        window.Width = 900;
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static List<Button> VisibleButtons(Control card) => [.. card.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible)];

    private static List<string?> VisibleTexts(Control card) =>
        [.. card.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible && EffectiveOpacity(text) > 0).Select(text => text.Text)];

    private static double EffectiveOpacity(Visual visual) => visual.GetSelfAndVisualAncestors().Aggregate(1.0, (opacity, ancestor) => opacity * ancestor.Opacity);

    private static Button Button(Control card, string name) => VisibleButtons(card).Single(button => AutomationProperties.GetName(button) == name);

    private static (bool, double) State(Button button) => (button.IsEffectivelyEnabled, button.Opacity);

    private static T Part<T>(GameCardComponent card, string name) where T : Control => card.FindControl<T>(name)!;

    private static double Translation(Visual visual) => ((TranslateTransform)((TransformGroup)visual.RenderTransform!).Children[1]).Y;

    private Task DispatchAsync(Func<Task> action) => fixture.Session.Dispatch(async () =>
    {
        await action();
        return true;
    }, TestContext.Current.CancellationToken);
}
