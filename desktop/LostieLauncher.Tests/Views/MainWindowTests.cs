using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LostieLauncher.Controls;
using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.ViewModels;
using LostieLauncher.Views;
using LostieLauncher.Views.Components;
using LostieLauncher.Views.Dialogs;
using LostieLauncher.Views.Partials;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace LostieLauncher.Tests.Views;

[Collection(AvaloniaCollection.Name)]
public class MainWindowTests(AvaloniaApplicationFixture fixture) : IDisposable
{
    private readonly IContentService _contentService = Substitute.For<IContentService>();
    private readonly IDownloadLocationService _downloadLocationService = Substitute.For<IDownloadLocationService>();
    private readonly IUpdateService _updateService = Substitute.For<IUpdateService>();
    private HomeViewModel? _home;

    public void Dispose()
    {
        _home?.Dispose();
        GC.SuppressFinalize(this);
    }

    [Theory]
    [InlineData(Key.D1, RawInputModifiers.Alt, typeof(HomeViewModel))]
    [InlineData(Key.D2, RawInputModifiers.Alt, typeof(GamesViewModel))]
    [InlineData(Key.D3, RawInputModifiers.Alt, typeof(LibraryViewModel))]
    [InlineData(Key.D4, RawInputModifiers.Alt, typeof(SettingsViewModel))]
    [InlineData(Key.D2, RawInputModifiers.None, typeof(FaqsViewModel))]
    public Task Shortcut_WithoutAnyFocusedControl_NavigatesToItsView(Key key, RawInputModifiers modifiers, Type expected) => WithWindow((window, viewModel) =>
    {
        viewModel.NavigateToFaqsCommand.Execute(null);

        Press(window, key, modifiers);

        viewModel.CurrentViewModel.ShouldBeOfType(expected);
    });

    [Fact]
    public Task EscapeShortcut_WhenNoControlHandlesIt_HidesTheWindow() => WithWindow((window, _) =>
    {
        Press(window, Key.Escape);

        window.IsVisible.ShouldBeFalse();
    });

    [Fact]
    public Task EscapeShortcut_WhenAControlHandlesIt_KeepsTheWindowVisible() => WithWindow((window, _) =>
    {
        var button = Named(window, Strings.TitleGames);
        button.KeyDown += (_, e) => e.Handled = true;
        button.Focus();

        Press(window, Key.Escape);

        window.IsVisible.ShouldBeTrue();
    });

    [Fact]
    public Task MinimizeShortcut_WhenPressed_MinimizesTheWindow() => WithWindow((window, _) =>
    {
        Press(window, Key.M, RawInputModifiers.Control);

        window.WindowState.ShouldBe(WindowState.Minimized);
    });

    [Theory]
    [InlineData(typeof(HomeViewModel), 1)]
    [InlineData(typeof(GamesViewModel), 1)]
    [InlineData(typeof(LibraryViewModel), 1)]
    [InlineData(typeof(FaqsViewModel), 0)]
    [InlineData(typeof(SettingsViewModel), 0)]
    public Task RefreshShortcut_InEachView_ReloadsTheContentOnlyWhereItsButtonShows(Type view, int reloads) => WithWindow((window, viewModel) =>
    {
        Navigate(viewModel, view);
        _contentService.ClearReceivedCalls();

        Press(window, Key.F5);

        _contentService.ReceivedWithAnyArgs(reloads).GetHomeContentAsync(default, default);
    });

    [Theory]
    [InlineData(typeof(HomeViewModel), false)]
    [InlineData(typeof(HomeViewModel), true)]
    [InlineData(typeof(GamesViewModel), false)]
    [InlineData(typeof(GamesViewModel), true)]
    [InlineData(typeof(LibraryViewModel), false)]
    [InlineData(typeof(LibraryViewModel), true)]
    public Task Navigate_AwayFromAViewWithSkeletons_LetsTheViewBeCollected(Type viewModelType, bool isLoading) => WithWindow((window, viewModel) =>
    {
        var view = VisitAndLeave(window, viewModel, viewModelType, isLoading);

        CollectGarbage(window);

        view.IsAlive.ShouldBeFalse();
    });

    [Theory]
    [InlineData(typeof(HomeViewModel))]
    [InlineData(typeof(GamesViewModel))]
    [InlineData(typeof(LibraryViewModel))]
    public Task Skeletons_AreAnimatedOnlyWhileTheContentLoads(Type viewModelType) => WithWindow((window, viewModel) =>
    {
        Navigate(viewModel, viewModelType);
        SetLoading(viewModel.CurrentViewModel, true);
        Render(window);
        var blocks = window.ContentHost.GetVisualDescendants().OfType<Border>().Where(border => border.Theme == window.FindResource("SkeletonBlockStyle")).ToList();
        bool AreAllMoving() => blocks.All(block => ((ILinearGradientBrush)block.Background!).StartPoint.Point.X > -1);

        var movingWhileLoading = RenderUntil(window, AreAllMoving);
        SetLoading(viewModel.CurrentViewModel, false);
        Render(window);
        var restingPoints = blocks.Select(block => ((ILinearGradientBrush)block.Background!).StartPoint.Point.X).Distinct().ToList();
        SetLoading(viewModel.CurrentViewModel, true);
        var movingWhenLoadingAgain = RenderUntil(window, AreAllMoving);

        blocks.ShouldNotBeEmpty();
        (movingWhileLoading, movingWhenLoadingAgain).ShouldBe((true, true));
        restingPoints.ShouldBe([-1]);
    });

    [Fact]
    public Task Show_AfterChainedScaleChangesInTheTray_RecoversItsSize() => WithWindow((window, _) =>
    {
        var sizes = new List<Size>();

        foreach (var (scaling, resizedByWindows) in new[] { (2.0, new Size(1000, 650)), (1.0, new Size(1920, 1032)), (2.0, new Size(500, 325)) })
        {
            window.Hide();
            ChangeScreen(window, new PixelSize(3840, 2064), scaling);
            (window.Width, window.Height) = (resizedByWindows.Width, resizedByWindows.Height);
            window.Show();
            Dispatcher.UIThread.RunJobs();
            sizes.Add(window.Bounds.Size);
        }

        sizes.ShouldAllBe(size => size == new Size(1000, 650));
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task Restore_AfterAScreenWhereItDidNotFit_RecoversItsSize(bool fromTheTray) => WithWindow((window, _) =>
    {
        void Leave()
        {
            if (fromTheTray) window.Hide();
            else window.WindowState = WindowState.Minimized;
        }

        void Return()
        {
            if (fromTheTray) window.Show();
            else window.WindowState = WindowState.Normal;
            Dispatcher.UIThread.RunJobs();
        }

        Leave();
        ChangeScreen(window, new PixelSize(1920, 1032), 2);
        Return();
        var limited = window.Bounds.Size;
        Leave();
        ChangeScreen(window, new PixelSize(1920, 1032), 1);
        Return();

        (limited, window.Bounds.Size).ShouldBe((new Size(960, 516), new Size(1000, 650)));
    });

    [Fact]
    public Task Screens_WhenTheyChangeWithTheWindowVisible_FitItAgain() => WithWindow((window, _) =>
    {
        ChangeScreen(window, new PixelSize(1920, 1032), 2);
        NotifyScreensChanged(window);
        var limited = window.Bounds.Size;
        ChangeScreen(window, new PixelSize(1920, 1032), 1);
        NotifyScreensChanged(window);

        (limited, window.Bounds.Size).ShouldBe((new Size(960, 516), new Size(1000, 650)));
    });

    [Theory]
    [InlineData(2.0, 1840, 764)]
    [InlineData(1.0, 2500, 1300)]
    public Task Show_WhenTheScaleChangedInTheTray_MovesTheWindowOnlyIfItNoLongerFits(double scaling, int x, int y) => WithWindow((window, _) =>
    {
        ChangeScreen(window, new PixelSize(3840, 2064), 1.25);
        NotifyScreensChanged(window);
        window.Position = new PixelPoint(2500, 1300);
        window.Hide();
        ChangeScreen(window, new PixelSize(3840, 2064), scaling);

        window.Show();

        window.Position.ShouldBe(new PixelPoint(x, y));
    });

    [Theory]
    [InlineData(2.0, 1920, 1032, 960, 516, 1920, 0)]
    [InlineData(1.0, 800, 600, 800, 600, 1920, 0)]
    [InlineData(2.0, 3840, 2064, 1000, 650, 2500, 300)]
    public Task Move_ToAnotherScreen_FitsTheWindowThereAndBack(double scaling, int areaWidth, int areaHeight, double width, double height, int x, int y) => WithWindow((window, _) =>
    {
        AddScreen(window, new PixelRect(1920, 0, areaWidth, areaHeight), scaling);

        window.SetRenderScaling(scaling);
        window.Position = new PixelPoint(2500, 300);
        Dispatcher.UIThread.RunJobs();
        var there = (window.Bounds.Size, window.Position);
        window.SetRenderScaling(1);
        window.Position = new PixelPoint(100, 100);
        Dispatcher.UIThread.RunJobs();

        there.ShouldBe((new Size(width, height), new PixelPoint(x, y)));
        (window.Bounds.Size, window.Position).ShouldBe((new Size(1000, 650), new PixelPoint(100, 100)));
    });

    [Fact]
    public Task Show_OnAnotherScreenWhereItDoesNotFit_FitsTheWindowThere() => WithWindow((window, _) =>
    {
        AddScreen(window, new PixelRect(1920, 0, 1920, 1032), 2);
        window.Hide();
        window.SetRenderScaling(2);
        window.Position = new PixelPoint(2500, 300);

        window.Show();
        Dispatcher.UIThread.RunJobs();

        (window.Bounds.Size, window.Position).ShouldBe((new Size(960, 516), new PixelPoint(1920, 0)));
    });

    [Fact]
    public Task Drag_ToAnotherScreenWhereItDoesNotFit_FitsTheWindowOnlyWhenItEnds() => WithWindow((window, _) =>
    {
        AddScreen(window, new PixelRect(1920, 0, 1920, 1032), 2);
        var position = new PixelPoint(2500, 300);
        var whileDragging = (default(Size), default(PixelPoint));

        Drag(window, () =>
        {
            window.SetRenderScaling(2);
            window.Position = position;
            NotifyScreensChanged(window);
            whileDragging = (window.Bounds.Size, window.Position);
        });

        whileDragging.ShouldBe((new Size(1000, 650), position));
        (window.Bounds.Size, window.Position).ShouldBe((new Size(960, 516), new PixelPoint(1920, 0)));
    });

    [Fact]
    public Task Drag_ToAnotherScreenWhereItsSizeIsTheSame_LeavesTheWindowWhereItIsDropped() => WithWindow((window, _) =>
    {
        AddScreen(window, new PixelRect(1920, 0, 1920, 1280), 1);
        var position = new PixelPoint(1700, 900);

        Drag(window, () => window.Position = position);
        window.Hide();
        window.Show();
        Dispatcher.UIThread.RunJobs();

        window.Position.ShouldBe(position);
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task Screens_WhenOnlyAnotherOneChanges_KeepAWindowThatIsPartlyOutside(bool isVisible) => WithWindow((window, _) =>
    {
        var other = AddScreen(window, new PixelRect(1920, 0, 1920, 1280), 1);
        var position = new PixelPoint(-300, 900);
        window.Position = position;
        Dispatcher.UIThread.RunJobs();

        if (!isVisible) window.Hide();
        SetScreen(other, new PixelRect(1920, 0, 1920, 1032), 2);
        NotifyScreensChanged(window);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        window.Position.ShouldBe(position);
    });

    [Fact]
    public Task Show_WhenTheScreensAreTheSame_KeepsAWindowThatIsPartlyOutside() => WithWindow((window, _) =>
    {
        var position = new PixelPoint(-300, 1100);
        window.Position = position;

        window.Hide();
        window.Show();

        window.Position.ShouldBe(position);
    });

    [Fact]
    public Task ToolTips_OnAnyControl_WaitOneSecond() => WithWindow((window, _) =>
        ToolTip.GetShowDelay(Named(window, Strings.TitleHome)).ShouldBe(1000));

    [Fact]
    public Task Close_WhenTheUserAsksForIt_OnlyHidesTheWindow() => WithWindow((window, _) =>
    {
        var closed = false;
        window.Closed += (_, _) => closed = true;

        window.Close();

        (window.IsVisible, closed).ShouldBe((false, false));
    });

    [Theory]
    [InlineData(Key.Enter, typeof(HomeViewModel))]
    [InlineData(Key.Space, typeof(GamesViewModel))]
    public Task NavigationButton_WhenFocusedAndAKeyIsPressed_OnlyNavigatesWithSpace(Key key, Type expected) => WithWindow((window, viewModel) =>
    {
        Named(window, Strings.TitleGames).Focus();

        Press(window, key);

        viewModel.CurrentViewModel.ShouldBeOfType(expected);
    });

    [Theory]
    [InlineData(typeof(HomeViewModel), "TooltipRefresh,Twitch,YouTube,Twitter / X,TooltipMinimize,TooltipClose")]
    [InlineData(typeof(GamesViewModel), "TooltipRefresh,TooltipMinimize,TooltipClose")]
    [InlineData(typeof(LibraryViewModel), "TooltipRefresh,TooltipMinimize,TooltipClose")]
    [InlineData(typeof(FaqsViewModel), "TooltipMinimize,TooltipClose")]
    [InlineData(typeof(SettingsViewModel), "GitHub,TooltipMinimize,TooltipClose")]
    public Task TitleBar_ForEachView_ShowsItsButtonsWithAccessibleNames(Type view, string expected) => WithWindow((window, viewModel) =>
    {
        Navigate(viewModel, view);
        Dispatcher.UIThread.RunJobs();

        var names = window.GetVisualDescendants().OfType<Button>()
            .Where(button => button.IsEffectivelyVisible && button.TranslatePoint(default, window)!.Value.Y < 50)
            .Select(AutomationProperties.GetName);

        names.ShouldBe(expected.Split(',').Select(Text));
    });

    [Theory]
    [InlineData("TitleHome", Key.Down, "TitleGames")]
    [InlineData("TitleHome", Key.Up, "TooltipRefresh")]
    [InlineData("TitleHome", Key.Left, null)]
    [InlineData("TitleHome", Key.Right, null)]
    [InlineData("TitleSettings", Key.Down, "TitleHome")]
    [InlineData("TooltipRefresh", Key.Left, "TitleHome")]
    [InlineData("TooltipRefresh", Key.Right, "Twitch")]
    [InlineData("TooltipRefresh", Key.Up, null)]
    [InlineData("TooltipClose", Key.Right, "TitleHome")]
    [InlineData(null, Key.Left, "TitleHome")]
    [InlineData(null, Key.Right, "TitleHome")]
    [InlineData(null, Key.Down, "TooltipRefresh")]
    public Task Arrow_FromEachEdge_MovesTheFocusToTheExpectedControl(string? from, Key key, string? to) => WithWindow((window, _) =>
    {
        Control Find(string? name) => name is null ? window.ContentHost : Named(window, Text(name));
        Find(from).Focus();

        Press(window, key);

        window.FocusManager!.GetFocusedElement().ShouldBe(Find(to));
    });

    [Fact]
    public Task Arrow_AfterPassingThroughTheContent_StartsFromTheFirstButton() => WithWindow((window, _) =>
    {
        Named(window, Strings.TitleLibrary).Focus();

        Press(window, Key.Left);
        Press(window, Key.Right);

        window.FocusManager!.GetFocusedElement().ShouldBe(Named(window, Strings.TitleHome));
    });

    [Fact]
    public Task Arrow_WithoutAnyFocusedControl_DoesNotMoveTheFocus() => WithWindow((window, _) =>
    {
        Press(window, Key.Down);

        window.FocusManager!.GetFocusedElement().ShouldBeNull();
    });

    [Fact]
    public Task Content_WhenClicked_KeepsTheFocusWhereItWas() => WithWindow((window, _) =>
    {
        var games = Named(window, Strings.TitleGames);
        var text = window.ContentHost.GetVisualDescendants().OfType<TextBlock>().First(block => block.IsEffectivelyVisible);
        games.Focus();

        window.MouseDown(text.TranslatePoint(new Point(5, 5), window)!.Value, MouseButton.Left);
        window.MouseUp(text.TranslatePoint(new Point(5, 5), window)!.Value, MouseButton.Left);

        window.FocusManager!.GetFocusedElement().ShouldBe(games);
    });

    [Theory]
    [InlineData(typeof(HomeViewModel), typeof(HomeView))]
    [InlineData(typeof(GamesViewModel), typeof(GamesView))]
    [InlineData(typeof(LibraryViewModel), typeof(LibraryView))]
    [InlineData(typeof(FaqsViewModel), typeof(FaqsView))]
    [InlineData(typeof(SettingsViewModel), typeof(SettingsView))]
    public Task Content_ForEachMigratedView_ShowsIt(Type viewModelType, Type viewType) => WithWindow((window, viewModel) =>
    {
        Navigate(viewModel, viewModelType);
        Dispatcher.UIThread.RunJobs();

        window.ContentHost.GetVisualDescendants().OfType<UserControl>().First().ShouldBeOfType(viewType);
    });

    [Fact]
    public Task Games_WhileLoadingThenEmpty_CanNavigateToLibrary() => WithWindow((window, viewModel) =>
    {
        viewModel.NavigateToGamesCommand.Execute(null);
        var games = viewModel.CurrentViewModel.ShouldBeOfType<GamesViewModel>();
        games.IsLoading = true;
        Dispatcher.UIThread.RunJobs();
        window.ContentHost.GetVisualDescendants().OfType<GameCardSkeleton>().Count(card => card.IsEffectivelyVisible).ShouldBe(5);

        games.IsLoading = false;
        Dispatcher.UIThread.RunJobs();
        var button = window.ContentHost.GetVisualDescendants().OfType<Button>().Single(button => button.IsEffectivelyVisible);
        button.Content.ShouldBe(Strings.GamesGoToLibrary);
        button.Focus();
        Press(window, Key.Space);

        viewModel.IsLibraryActive.ShouldBeTrue();
    });

    [Fact]
    public Task Games_InstalledGameShowsUpdate_TracksProgressAndActions() => WithWindow((window, viewModel) =>
    {
        viewModel.NavigateToGamesCommand.Execute(null);
        var games = viewModel.CurrentViewModel.ShouldBeOfType<GamesViewModel>();
        var game = new InstalledGameInfo { Nombre = "Test", HasUpdate = true, UpdateVersion = "2.0" };
        games.InstalledGames = [game];
        Dispatcher.UIThread.RunJobs();

        var card = window.ContentHost.GetVisualDescendants().OfType<GameCardComponent>().Single();
        game.IsUpdating = true;
        game.DownloadStatus = GameDownloadStatus.Downloading;
        game.DownloadProgressValue = 37;
        Dispatcher.UIThread.RunJobs();

        card.CardMode.ShouldBe(GameCardMode.Games);
        card.GameTitle.ShouldBe(game.Nombre);
        card.UpdateVersion.ShouldBe(game.UpdateVersion);
        card.IsUpdating.ShouldBeTrue();
        card.DownloadStatus.ShouldBe(game.DownloadStatus);
        card.DownloadProgress.ShouldBe(37);
        card.PlayCommand.ShouldBeSameAs(games.PlayCommand);
        card.UpdateCommand.ShouldBeSameAs(games.UpdateCommand);
        card.OpenFolderCommand.ShouldBeSameAs(games.OpenFolderCommand);
        card.OpenHelpFolderCommand.ShouldBeSameAs(games.OpenHelpFolderCommand);
        card.SwitchToSpecialVersionCommand.ShouldBeSameAs(games.SwitchToSpecialVersionCommand);
        card.UninstallCommand.ShouldBeSameAs(games.UninstallCommand);
    });

    [Fact]
    public Task Library_EmptyOfflineAfterLoading_ShowsMaintenanceAndRetry() => WithWindow((window, viewModel) =>
    {
        viewModel.NavigateToLibraryCommand.Execute(null);
        var library = viewModel.CurrentViewModel.ShouldBeOfType<LibraryViewModel>();
        library.IsLoading = true;
        Dispatcher.UIThread.RunJobs();
        window.ContentHost.GetVisualDescendants().OfType<GameCardSkeleton>().Count(card => card.IsEffectivelyVisible).ShouldBe(6);

        library.IsOfflineMode = true;
        library.IsLoading = false;
        Dispatcher.UIThread.RunJobs();

        var content = window.ContentHost.GetVisualDescendants();
        var messages = content.OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).Select(text => text.Text);
        messages.ShouldContain(Strings.HomeContentUnavailable);
        messages.ShouldContain(Strings.ServerMaintenanceNotificationMessage);
        messages.ShouldNotContain(Strings.LibraryNoContent);
        var retry = content.OfType<Button>().Single(button => button.IsEffectivelyVisible);
        retry.Content.ShouldBe(Strings.BtnRetry);
        retry.Command.ShouldBeSameAs(library.RetryCommand);
    });

    [Fact]
    public Task Library_ClickingCardBackground_FocusesScrollerBeforeListInTabOrder() => WithWindow((window, viewModel) =>
    {
        viewModel.NavigateToLibraryCommand.Execute(null);
        var library = viewModel.CurrentViewModel.ShouldBeOfType<LibraryViewModel>();
        library.Games = [new GameInfo { Nombre = "Test" }];
        Dispatcher.UIThread.RunJobs();
        var card = window.ContentHost.GetVisualDescendants().OfType<GameCardComponent>().Single();
        var point = card.TranslatePoint(new Point(210, 14), window)!.Value;

        window.MouseMove(point);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);

        card.FindAncestorOfType<ScrollViewer>()!.IsFocused.ShouldBeTrue();
        Press(window, Key.Tab);
        card.FindAncestorOfType<ItemsControl>()!.IsFocused.ShouldBeTrue();
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task Library_UpdateRequestedBeforeOrAfterBinding_BringsLastCardIntoView(bool pending) => WithWindow((window, viewModel) =>
    {
        viewModel.NavigateToLibraryCommand.Execute(null);
        var library = viewModel.CurrentViewModel.ShouldBeOfType<LibraryViewModel>();
        library.Games = [.. Enumerable.Range(1, 15).Select(index => new GameInfo { Nombre = $"Game {index}" })];
        library.IsContentStale = true;
        Dispatcher.UIThread.RunJobs();
        var view = window.ContentHost.GetVisualDescendants().OfType<LibraryView>().Single();
        var scroll = view.GetVisualDescendants().OfType<ScrollViewer>().Single(scroll => scroll.IsEffectivelyVisible);
        scroll.Offset.Y.ShouldBe(0);
        if (pending) view.DataContext = null;
        _downloadLocationService.Probe(Arg.Any<string>()).Returns(new DirectoryProbeResult(DirectoryProbeOutcome.CannotCreate, string.Empty, null));
        _contentService.GetGameDirectory(Arg.Any<string>()).Returns(_ =>
        {
            if (library.PendingScrollGameId is not null) view.DataContext = library;
            return string.Empty;
        });

        var last = library.Games.Last();
        library.StartUpdateCommand.ExecuteAsync(new GameDownloadArgs(last.GameId, last.Version, last.RutaRelativa)).IsCompletedSuccessfully.ShouldBeTrue();
        Dispatcher.UIThread.RunJobs();

        var card = view.GetVisualDescendants().OfType<GameCardComponent>().Last();
        card.GameId.ShouldBe(last.GameId);
        card.CardMode.ShouldBe(GameCardMode.Library);
        card.DownloadCommand.ShouldBeSameAs(library.StartDownloadCommand);
        card.LibraryUpdateCommand.ShouldBeSameAs(library.StartUpdateCommand);
        card.PauseDownloadCommand.ShouldBeSameAs(library.PauseDownloadCommand);
        card.CancelDownloadCommand.ShouldBeSameAs(library.CancelDownloadCommand);
        view.GetVisualDescendants().OfType<ContentStatusBanner>().Single().IsOutOfDateWarningVisible.ShouldBeTrue();
        scroll.Offset.Y.ShouldBeGreaterThan(0);
        card.TranslatePoint(new Point(0, card.Bounds.Height), scroll)!.Value.Y.ShouldBeLessThanOrEqualTo(scroll.Bounds.Height + 1);
    });

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public Task EscapeShortcut_WithAnOpenListInSettings_OnlyClosesTheList(int index) => WithWindow((window, viewModel) =>
    {
        Navigate(viewModel, typeof(SettingsViewModel));
        Dispatcher.UIThread.RunJobs();
        var comboBox = window.GetVisualDescendants().OfType<LauncherComboBox>().ElementAt(index);
        comboBox.Focus();
        Press(window, Key.F4);
        Dispatcher.UIThread.RunJobs();
        var opened = comboBox.IsDropDownOpen;

        Press(window, Key.Escape);
        var afterFirst = (comboBox.IsDropDownOpen, window.IsVisible);
        Press(window, Key.Escape);

        opened.ShouldBeTrue();
        afterFirst.ShouldBe((false, true));
        window.IsVisible.ShouldBeFalse();
    });

    [Theory]
    [InlineData(2, true)]
    [InlineData(0, false)]
    public Task EscapeShortcut_InTheReadOnlyFolderField_HidesTheWindowOnlyWithoutItsMenu(int selected, bool hasMenu) => WithWindow((window, viewModel) =>
    {
        Navigate(viewModel, typeof(SettingsViewModel));
        Dispatcher.UIThread.RunJobs();
        var folder = window.GetVisualDescendants().OfType<LauncherTextBox>().Single();
        folder.Text = "C:\\Games";
        folder.Focus();
        folder.SelectionEnd = selected;

        Press(window, Key.Apps);
        var opened = folder.ContextFlyout!.IsOpen;
        Press(window, Key.Escape);

        (opened, folder.ContextFlyout!.IsOpen, window.IsVisible).ShouldBe((hasMenu, false, hasMenu));
    });

    [Fact]
    public Task ClearSearch_FromTheKeyboard_LeavesTheFocusInTheContent() => WithWindow((window, viewModel) =>
    {
        Navigate(viewModel, typeof(FaqsViewModel));
        ((FaqsViewModel)viewModel.CurrentViewModel!).SearchText = "la";
        Dispatcher.UIThread.RunJobs();
        Named(window, Strings.TooltipClearFaqSearch).Focus();

        Press(window, Key.Enter);
        var focused = window.FocusManager!.GetFocusedElement();
        Press(window, Key.Tab);

        focused.ShouldBe(window.ContentHost);
        window.FocusManager!.GetFocusedElement().ShouldBeOfType<LauncherTextBox>();
    });

    [Fact]
    public Task ScrollBarOfTheContent_WhenPressed_KeepsTheFocusWhereItWas() => WithWindow((window, _) =>
    {
        var games = Named(window, Strings.TitleGames);
        var scroller = new ScrollViewer { Content = new Border { Height = 5000 } };
        window.ContentHost.Content = scroller;
        Dispatcher.UIThread.RunJobs();
        var bar = scroller.GetVisualDescendants().OfType<ScrollBar>().Single();
        var point = bar.TranslatePoint(new Point(4, bar.Bounds.Height - 20), window)!.Value;
        games.Focus();

        window.MouseMove(point);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);

        scroller.Offset.Y.ShouldBeGreaterThan(0);
        games.IsFocused.ShouldBeTrue();
    });

    [Fact]
    public Task ToolTip_WhenAButtonIsReachedWithTheKeyboard_OpensAfterItsDelayAndFollowsTheFocus() => WithWindow((window, _) =>
    {
        var refresh = Named(window, Strings.TooltipRefresh);
        var twitch = Named(window, "Twitch");
        ToolTip.SetBetweenShowDelay(refresh, 0);

        Press(window, Key.Tab);
        var openAtOnce = ToolTip.GetIsOpen(refresh);
        Wait(ToolTip.GetShowDelay(refresh) + 100);
        var openAfterTheDelay = ToolTip.GetIsOpen(refresh);
        Press(window, Key.Tab);

        (openAtOnce, openAfterTheDelay).ShouldBe((false, true));
        (ToolTip.GetIsOpen(refresh), ToolTip.GetIsOpen(twitch)).ShouldBe((false, true));
        Press(window, Key.LeftCtrl);
        (ToolTip.GetIsOpen(twitch), twitch.IsSet(ToolTip.PlacementProperty)).ShouldBe((false, false));
    });

    [Fact]
    public Task ToolTip_WhenTheWindowIsClickedElsewhere_Closes() => WithWindow((window, _) =>
    {
        var refresh = OpenRefreshToolTip(window);

        window.MouseDown(new Point(500, 400), MouseButton.Left);

        ToolTip.GetIsOpen(refresh).ShouldBeFalse();
    });

    [Fact]
    public Task ToolTip_WhenCtrlIsPressedBeforeItsDelay_StillOpens() => WithWindow((window, _) =>
    {
        var refresh = Named(window, Strings.TooltipRefresh);
        ToolTip.SetShowDelay(refresh, 500);
        ToolTip.SetBetweenShowDelay(refresh, 0);

        Press(window, Key.Tab);
        Press(window, Key.LeftCtrl);
        Wait(700);

        ToolTip.GetIsOpen(refresh).ShouldBeTrue();
    });

    [Theory]
    [InlineData(5000, true)]
    [InlineData(50, false)]
    public Task ToolTip_WhenAnotherClosedShortlyBefore_OpensWithoutItsDelay(int betweenShowDelay, bool expected) => WithWindow((window, _) =>
    {
        var twitch = Named(window, "Twitch");
        OpenRefreshToolTip(window);
        ToolTip.SetBetweenShowDelay(twitch, betweenShowDelay);
        Press(window, Key.LeftCtrl);
        Wait(100);

        Press(window, Key.Tab);

        ToolTip.GetIsOpen(twitch).ShouldBe(expected);
    });

    [Fact]
    public Task ToolTip_WhenADialogOpensAndCloses_ReplacesTheOneOfTheOtherWindowAtOnce() => WithWindow((window, _) =>
    {
        var refresh = OpenRefreshToolTip(window);
        var openInTheDialog = false;
        ToolTip.SetBetweenShowDelay(refresh, 5000);
        Dispatcher.UIThread.Post(() =>
        {
            var dialog = window.OwnedWindows.Single();
            try
            {
                var close = Named(dialog, Strings.TooltipClose);
                ToolTip.SetBetweenShowDelay(close, 5000);
                Press(dialog, Key.Tab);
                openInTheDialog = ToolTip.GetIsOpen(close);
            }
            finally
            {
                dialog.Close();
            }
        });

        CustomMessageBox.Show("Title", "Message", owner: window);

        (openInTheDialog, ToolTip.GetIsOpen(refresh)).ShouldBe((true, true));
    });

    [Fact]
    public Task ToolTip_WhenAButtonIsClicked_DoesNotOpenFromTheFocus() => WithWindow((window, _) =>
    {
        var games = Named(window, Strings.TitleGames);
        var position = games.TranslatePoint(new Point(5, 5), window)!.Value;
        ToolTip.SetShowDelay(games, 20);
        Press(window, Key.LeftCtrl);

        window.MouseDown(position, MouseButton.Left);
        window.MouseMove(new Point(500, 400));
        Wait(100);

        (window.FocusManager!.GetFocusedElement(), ToolTip.GetIsOpen(games)).ShouldBe((games, false));
    });

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public Task ToolTip_WhenTheWindowIsActivatedAgain_OpensIfTheKeyboardWasUsedLast(bool mouseMoved, bool expected) => WithWindow((window, _) =>
    {
        var refresh = Named(window, Strings.TooltipRefresh);
        var other = new Window();
        ToolTip.SetShowDelay(refresh, 20);
        Press(window, Key.Tab);
        Wait(100);
        var beforeLeaving = ToolTip.GetIsOpen(refresh);
        other.Show();
        Dispatcher.UIThread.RunJobs();
        var whileInactive = ToolTip.GetIsOpen(refresh);

        if (mouseMoved) window.MouseMove(new Point(500, 400));
        other.Close();
        window.Activate();
        Dispatcher.UIThread.RunJobs();
        Wait(100);

        (beforeLeaving, whileInactive).ShouldBe((true, false));
        (window.FocusManager!.GetFocusedElement(), ToolTip.GetIsOpen(refresh)).ShouldBe((refresh, expected));
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task ToolTip_WhenClosingItMovesTheFocus_KeepsTheOneOfTheNewOwner(bool newOwnerHasToolTip) => WithWindow((window, _) =>
    {
        var refresh = OpenRefreshToolTip(window);
        var next = newOwnerHasToolTip ? Named(window, "Twitch") : window.ContentHost;
        ToolTip.SetBetweenShowDelay(next, 5000);
        ToolTip.AddToolTipClosingHandler(refresh, (_, _) => next.Focus());

        Press(window, Key.LeftCtrl);

        (ToolTip.GetIsOpen(refresh), refresh.IsSet(ToolTip.PlacementProperty)).ShouldBe((false, false));
        (ToolTip.GetIsOpen(next), next.IsSet(ToolTip.PlacementProperty)).ShouldBe((newOwnerHasToolTip, newOwnerHasToolTip));
        window.MouseDown(new Point(500, 400), MouseButton.Left);
        ToolTip.GetIsOpen(next).ShouldBeFalse();
    });

    public static readonly TheoryData<string, bool> WaysToLeaveTheScreen = new MatrixTheoryData<string, bool>(["Escape", "CloseButton", "Close", "MinimizeShortcut", "Minimize"], [true, false]);

    [Theory]
    [MemberData(nameof(WaysToLeaveTheScreen))]
    public Task ToolTip_WhenTheWindowLeavesTheScreen_ClosesAndDoesNotReturnWithIt(string way, bool openedByKeyboard) => WithWindow((window, _) =>
    {
        var refresh = Named(window, Strings.TooltipRefresh);
        ToolTip.SetShowDelay(refresh, 20);
        if (openedByKeyboard)
        {
            Press(window, Key.Tab);
        }
        else
        {
            refresh.Focus();
            window.MouseMove(refresh.TranslatePoint(new Point(5, 5), window)!.Value);
        }

        Wait(100);
        var opened = ToolTip.GetIsOpen(refresh);

        Leave(window, way);
        Wait(100);
        var whileAway = ToolTip.GetIsOpen(refresh);
        Return(window);
        Wait(200);

        (opened, whileAway, ToolTip.GetIsOpen(refresh)).ShouldBe((true, false, false));
    });

    [Theory]
    [MemberData(nameof(WaysToLeaveTheScreen))]
    public Task ToolTip_WhenTheWindowLeavesTheScreenBeforeItsDelay_NeverOpens(string way, bool byKeyboard) => WithWindow((window, _) =>
    {
        var refresh = Named(window, Strings.TooltipRefresh);
        var opened = false;
        ToolTip.SetShowDelay(refresh, 100);
        ToolTip.SetBetweenShowDelay(refresh, -1);
        ToolTip.AddToolTipOpeningHandler(refresh, (_, _) => opened = true);
        if (byKeyboard) Press(window, Key.Tab);
        else window.MouseMove(refresh.TranslatePoint(new Point(5, 5), window)!.Value);

        Leave(window, way);
        Return(window);
        Wait(300);

        opened.ShouldBeFalse();
    });

    [Theory]
    [InlineData("Escape", false)]
    [InlineData("Minimize", false)]
    [InlineData("Minimize", true)]
    public Task ToolTip_WhenADialogUsesTheKeyboardWhileTheWindowIsAway_DoesNotReturnWithTheWindow(string way, bool activatesFirst) => WithWindow((window, _) =>
    {
        var refresh = Named(window, Strings.TooltipRefresh);
        ToolTip.SetShowDelay(refresh, 20);
        Press(window, Key.Tab);
        Leave(window, way);
        var dialog = new Window();
        Dispatcher.UIThread.Post(() =>
        {
            Press(dialog, Key.Enter);
            dialog.Close();
        });
        dialog.ShowAndWait(null);

        if (activatesFirst)
        {
            window.Activate();
            Dispatcher.UIThread.RunJobs();
        }

        Return(window);
        Wait(200);

        (window.FocusManager!.GetFocusedElement(), ToolTip.GetIsOpen(refresh)).ShouldBe((refresh, false));
    });

    [Fact]
    public Task ToolTip_WhenThePointerReachesAButtonAfterRestoringTheWindow_Opens() => WithWindow((window, _) =>
    {
        var refresh = Named(window, Strings.TooltipRefresh);
        var position = refresh.TranslatePoint(new Point(5, 5), window)!.Value;
        ToolTip.SetShowDelay(refresh, 20);
        window.MouseMove(position);
        Wait(100);
        Leave(window, "Escape");
        Return(window);

        window.MouseMove(new Point(500, 400));
        window.MouseMove(position);
        Wait(100);

        ToolTip.GetIsOpen(refresh).ShouldBeTrue();
    });

    private static void Leave(MainWindow window, string way)
    {
        if (way == "Escape") Press(window, Key.Escape);
        else if (way == "CloseButton") Named(window, Strings.TooltipClose).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        else if (way == "Close") window.Close();
        else if (way == "MinimizeShortcut") Press(window, Key.M, RawInputModifiers.Control);
        else window.WindowState = WindowState.Minimized;

        Dispatcher.UIThread.RunJobs();
        (window.IsVisible && window.WindowState != WindowState.Minimized).ShouldBeFalse();
    }

    private static void Return(MainWindow window)
    {
        window.Show();
        window.WindowState = WindowState.Normal;
        window.Activate();
        Dispatcher.UIThread.RunJobs();
    }

    private static void ChangeScreen(Window window, PixelSize workingArea, double scaling)
    {
        SetScreen(window.Screens.Primary!, new PixelRect(workingArea), scaling);
        window.SetRenderScaling(scaling);
    }

    private static void NotifyScreensChanged(Window window)
    {
        var screens = PlatformScreens(window);
        ((Action)screens.GetType().GetProperty("Changed")!.GetValue(screens)!)();
        Dispatcher.UIThread.RunJobs();
    }

    [Theory]
    [InlineData("Enter")]
    [InlineData("Escape")]
    [InlineData("OkButton")]
    [InlineData("CloseButton")]
    public Task CheckForUpdates_WhenItsMessageCloses_ReturnsTheFocusToTheButton(string way) => WithWindow((window, viewModel) =>
    {
        var button = FocusCheckForUpdates(window, viewModel);

        CheckForUpdates(window, () => { }, way);

        window.FocusManager!.GetFocusedElement().ShouldBe(button);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task CheckForUpdates_WhenTheUserMovesOnMeanwhile_DoesNotTakeTheFocusBack(bool toAnotherView) => WithWindow((window, viewModel) =>
    {
        FocusCheckForUpdates(window, viewModel);
        var elsewhere = Named(window, Strings.TitleFaqs);

        CheckForUpdates(window, () =>
        {
            if (toAnotherView) viewModel.NavigateToFaqsCommand.Execute(null);
            elsewhere.Focus();
        }, "Enter");

        window.FocusManager!.GetFocusedElement().ShouldBe(elsewhere);
    });

    private static Button FocusCheckForUpdates(MainWindow window, MainViewModel viewModel)
    {
        Navigate(viewModel, typeof(SettingsViewModel));
        Dispatcher.UIThread.RunJobs();
        var button = window.ContentHost.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, Strings.SettingsCheckForUpdates));
        button.Focus();
        return button;
    }

    private void CheckForUpdates(Window window, Action meanwhile, string wayToClose)
    {
        var search = new TaskCompletionSource();
        var closed = false;
        _updateService.CheckForUpdatesAsync(true).Returns(_ => ShowMessageAfterSearchingAsync());

        Press(window, Key.Enter);
        Dispatcher.UIThread.RunJobs();
        meanwhile();
        Dispatcher.UIThread.RunJobs();
        search.SetResult();
        Dispatcher.UIThread.RunJobs();

        closed.ShouldBeTrue();

        async Task ShowMessageAfterSearchingAsync()
        {
            await search.Task;
            Dispatcher.UIThread.Post(() => Close((CustomMessageBox)window.OwnedWindows.Single()));
            CustomMessageBox.Show("Title", "Message", owner: window);
            closed = true;
        }

        void Close(CustomMessageBox dialog)
        {
            if (wayToClose == "OkButton") dialog.OkPanel.GetVisualDescendants().OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            else if (wayToClose == "CloseButton") dialog.CloseButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            else dialog.KeyPress(Enum.Parse<Key>(wayToClose), RawInputModifiers.None, PhysicalKey.None, null);
        }
    }

    private static Screen AddScreen(Window window, PixelRect workingArea, double scaling)
    {
        var primary = window.Screens.Primary!;
        var screens = PlatformScreens(window);
        var added = (Screen)screens.GetType().GetMethod("CreateScreenFromKey", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(screens, [2])!;
        SetScreen(added, workingArea, scaling);
        typeof(Screen).GetProperty(nameof(Screen.IsPrimary))!.SetValue(added, false);

        var all = Array.CreateInstance(added.GetType().BaseType!, 2);
        all.SetValue(primary, 0);
        all.SetValue(added, 1);
        screens.GetType().BaseType!.GetField("_allScreens", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(screens, all);
        return added;
    }

    private static void SetScreen(Screen screen, PixelRect workingArea, double scaling)
    {
        typeof(Screen).GetProperty(nameof(Screen.WorkingArea))!.SetValue(screen, workingArea);
        typeof(Screen).GetProperty(nameof(Screen.Bounds))!.SetValue(screen, workingArea);
        typeof(Screen).GetProperty(nameof(Screen.Scaling))!.SetValue(screen, scaling);
    }

    private static object PlatformScreens(Window window) =>
        typeof(Screens).GetField("_iScreenImpl", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(window.Screens)!;

    private static void Drag(MainWindow window, Action move)
    {
        var handled = false;
        window.FitAfterDragging(0, 0x0231, 0, 0, ref handled);
        move();
        Dispatcher.UIThread.RunJobs();
        window.FitAfterDragging(0, 0x0232, 0, 0, ref handled);
        Dispatcher.UIThread.RunJobs();
        handled.ShouldBeFalse();
    }

    private static Button OpenRefreshToolTip(Window window)
    {
        var refresh = Named(window, Strings.TooltipRefresh);
        ToolTip.SetShowDelay(refresh, 20);
        Press(window, Key.Tab);
        Wait(100);
        ToolTip.SetShowDelay(refresh, 60000);
        ToolTip.GetIsOpen(refresh).ShouldBeTrue();
        return refresh;
    }

    private static void Wait(int milliseconds)
    {
        var frame = new DispatcherFrame();
        DispatcherTimer.RunOnce(() => frame.Continue = false, TimeSpan.FromMilliseconds(milliseconds));
        Dispatcher.UIThread.PushFrame(frame);
    }

    private static LostieLauncher.Content.IStrings Strings => SettingsViewModel.Instance.Strings;

    private static string Text(string name) => Strings.GetType().GetProperty(name)?.GetValue(Strings) as string ?? name;

    private static Button Named(Window window, string name) =>
        window.GetVisualDescendants().OfType<Button>().Single(button => AutomationProperties.GetName(button) == name);

    private static void Navigate(MainViewModel viewModel, Type view) => (view.Name switch
    {
        nameof(HomeViewModel) => viewModel.NavigateToHomeCommand,
        nameof(GamesViewModel) => viewModel.NavigateToGamesCommand,
        nameof(LibraryViewModel) => viewModel.NavigateToLibraryCommand,
        nameof(FaqsViewModel) => viewModel.NavigateToFaqsCommand,
        _ => viewModel.NavigateToSettingsCommand
    }).Execute(null);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference VisitAndLeave(MainWindow window, MainViewModel viewModel, Type viewModelType, bool isLoading)
    {
        Navigate(viewModel, typeof(FaqsViewModel));
        Render(window);
        Navigate(viewModel, viewModelType);
        SetLoading(viewModel.CurrentViewModel, isLoading);
        Render(window);
        var view = new WeakReference(window.ContentHost.Presenter!.Child.ShouldNotBeNull());
        Navigate(viewModel, typeof(FaqsViewModel));
        return view;
    }

    private static void SetLoading(object viewModel, bool isLoading) => viewModel.GetType().GetProperty(nameof(HomeViewModel.IsLoading))!.SetValue(viewModel, isLoading);

    private static void CollectGarbage(Window window)
    {
        for (var i = 0; i < 3; i++)
        {
            Render(window);
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }

    private static bool RenderUntil(Window window, Func<bool> done)
    {
        for (var i = 0; i < 200 && !done(); i++)
        {
            Wait(5);
            Render(window);
        }
        return done();
    }

    private static void Render(Window window)
    {
        window.UpdateLayout();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    private static void Press(Window window, Key key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPress(key, modifiers, PhysicalKey.None, null);
        window.KeyRelease(key, modifiers, PhysicalKey.None, null);
    }

    private Task WithWindow(Action<MainWindow, MainViewModel> act) => fixture.Dispatch(() =>
    {
        var viewModel = CreateViewModel();
        var window = new MainWindow(viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            act(window, viewModel);
        }
        finally
        {
            window.Closing += (_, e) => e.Cancel = false;
            window.Close();
        }
    });

    private MainViewModel CreateViewModel()
    {
        var settingsService = Substitute.For<ISettingsService>();
        settingsService.Load().Returns(new AppSettings());
        var manifestStore = Substitute.For<IInstalledGameManifestStore>();
        manifestStore.ReadAllAsync(Arg.Any<CancellationToken>()).Returns(Array.Empty<InstalledGameManifest>());
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([]));
        _contentService.GetLocalGamesAsync().Returns([]);
        _contentService.GetAllPlaytimesAsync().Returns(new Dictionary<Guid, int>());
        _contentService.GetHomeContentAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(new HomeContent());
        var global = new GlobalViewModel(new SynchronousUiDispatcher());
        var messageDialog = Substitute.For<IMessageDialog>();

        var settings = TestData.SettingsViewModel(settingsService: settingsService, global: global, updateService: _updateService);
        var library = new LibraryViewModel(_contentService, settingsService, Substitute.For<IDownloadService>(), global, new DownloadOptions(BaseUrl: "https://download.test"),
            _downloadLocationService, Substitute.For<IDownloadLocationNotifier>(), manifestStore, messageDialog, Substitute.For<ILibraryDialogs>());
        _home = new HomeViewModel(_contentService, Substitute.For<ITwitchLiveService>(), settings);
        var games = new GamesViewModel(_contentService, library, global, manifestStore, Substitute.For<INetworkCostService>(), messageDialog, new SynchronousUiDispatcher(), Substitute.For<IMainWindowState>());
        return new MainViewModel(global, _home, games, library, new FaqsViewModel(settings), settings);
    }
}
