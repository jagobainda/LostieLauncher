using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.ViewModels;

namespace LostieLauncher.Tests.ViewModels;

[Collection(AvaloniaCollection.Name)]
public class MainViewModelTests : IAsyncDisposable
{
    private readonly TempDirectoryFixture _gamesRoot = new("main-view-model");
    private readonly IContentService _contentService = Substitute.For<IContentService>();
    private readonly ITwitchLiveService _twitchLiveService = Substitute.For<ITwitchLiveService>();
    private readonly GlobalViewModel _global = new(new SynchronousUiDispatcher());
    private readonly List<HomeViewModel> _createdHomes = [];
    private HomeViewModel _home = null!;
    private SettingsViewModel _settings = null!;
    private GamesViewModel _games = null!;
    private LibraryViewModel _library = null!;
    private readonly ISettingsService _settingsService = Substitute.For<ISettingsService>();
    private readonly IDownloadService _downloadService = Substitute.For<IDownloadService>();
    private readonly IInstalledGameManifestStore _manifestStore = Substitute.For<IInstalledGameManifestStore>();
    private readonly INetworkCostService _networkCostService = Substitute.For<INetworkCostService>();
    private readonly IMessageDialog _messageDialog = Substitute.For<IMessageDialog>();
    private readonly DownloadOptions _downloadOptions = new(BaseUrl: "https://download.test");

    public MainViewModelTests(AvaloniaApplicationFixture _)
    {
        _settingsService.Load().Returns(new AppSettings());
        _manifestStore.ReadAllAsync(Arg.Any<CancellationToken>()).Returns(Array.Empty<InstalledGameManifest>());
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([]));
        _contentService.GetLocalGamesAsync().Returns([]);
        _contentService.GetAllPlaytimesAsync().Returns(new Dictionary<Guid, int>());
        _contentService.GetHomeContentAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(new HomeContent());
        _contentService.IsServerActionBlockedAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(false);
        _contentService.GetGameDirectory(Arg.Any<string>()).Returns(ci => _gamesRoot.Combine(ci.Arg<string>()));
    }

    private async Task<MainViewModel> CreateSutAsync(TimeSpan? backgroundRefreshInterval = null)
    {
        _settings = TestData.SettingsViewModel(settingsService: _settingsService, global: _global);
        _library = new LibraryViewModel(_contentService, _settingsService, _downloadService, _global, _downloadOptions,
            Substitute.For<IDownloadLocationService>(), Substitute.For<IDownloadLocationNotifier>(), _manifestStore, _messageDialog, Substitute.For<ILibraryDialogs>());
        await _library.LibraryLoadedTask;
        _home = backgroundRefreshInterval is { } interval
            ? new HomeViewModel(_contentService, _twitchLiveService, _settings, interval)
            : new HomeViewModel(_contentService, _twitchLiveService, _settings);
        _createdHomes.Add(_home);
        await _home.RefreshAsync();
        _games = new GamesViewModel(_contentService, _library, _global, _manifestStore, _networkCostService, _messageDialog, new SynchronousUiDispatcher(), Substitute.For<IMainWindowState>());
        await _games.RefreshAsync();
        var faqs = new FaqsViewModel(_settings);
        return new MainViewModel(_global, _home, _games, _library, faqs, _settings);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var home in _createdHomes)
        {
            home.Dispose();
            await home.BackgroundRefreshTask.WaitAsync(TimeSpan.FromSeconds(5));
        }

        _gamesRoot.Dispose();
        GC.SuppressFinalize(this);
    }

    private async Task EndMaintenanceAsync()
    {
        _contentService.ClearReceivedCalls();
        _contentService.IsServerActionBlockedAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(false);
        await _home.RefreshAsync();
    }

    [Fact]
    public async Task Constructor_DefaultsToHomeViewModelAsCurrent()
    {
        var vm = await CreateSutAsync();

        vm.IsHomeActive.ShouldBeTrue();
        vm.IsGamesActive.ShouldBeFalse();
        vm.IsLibraryActive.ShouldBeFalse();
        vm.IsSettingsActive.ShouldBeFalse();
    }

    [Fact]
    public async Task NavigateToGamesCommand_SwitchesCurrentViewModelAndUpdatesTitle()
    {
        var vm = await CreateSutAsync();
        var expectedTitle = SettingsViewModel.Instance.Strings.TitleGames;

        vm.NavigateToGamesCommand.Execute(null);

        vm.IsGamesActive.ShouldBeTrue();
        vm.CurrentTitle.ShouldBe(expectedTitle);
    }

    [Fact]
    public async Task NavigateToLibraryCommand_SwitchesCurrentViewModelAndUpdatesTitle()
    {
        var vm = await CreateSutAsync();
        var expectedTitle = SettingsViewModel.Instance.Strings.TitleLibrary;

        vm.NavigateToLibraryCommand.Execute(null);

        vm.IsLibraryActive.ShouldBeTrue();
        vm.CurrentTitle.ShouldBe(expectedTitle);
    }

    [Fact]
    public async Task NavigateToSettingsCommand_SwitchesCurrentViewModelAndUpdatesTitle()
    {
        var vm = await CreateSutAsync();
        var expectedTitle = SettingsViewModel.Instance.Strings.TitleSettings;

        vm.NavigateToSettingsCommand.Execute(null);

        vm.IsSettingsActive.ShouldBeTrue();
        vm.CurrentTitle.ShouldBe(expectedTitle);
    }

    [Fact]
    public async Task NavigateToHomeCommand_FromAnotherView_SwitchesBackToHome()
    {
        var vm = await CreateSutAsync();
        vm.NavigateToSettingsCommand.Execute(null);

        vm.NavigateToHomeCommand.Execute(null);

        vm.IsHomeActive.ShouldBeTrue();
    }

    [Fact]
    public async Task IsRefreshVisible_OnlyInHomeGamesAndLibrary()
    {
        var vm = await CreateSutAsync();

        vm.IsRefreshVisible.ShouldBeTrue();
        vm.NavigateToGamesCommand.Execute(null);
        vm.IsRefreshVisible.ShouldBeTrue();
        vm.NavigateToLibraryCommand.Execute(null);
        vm.IsRefreshVisible.ShouldBeTrue();
        vm.NavigateToFaqsCommand.Execute(null);
        vm.IsRefreshVisible.ShouldBeFalse();
        vm.NavigateToSettingsCommand.Execute(null);
        vm.IsRefreshVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task CurrentViewModelChange_RaisesPropertyChangedForActiveFlags()
    {
        var vm = await CreateSutAsync();
        using var recorder = new PropertyChangedRecorder(vm);

        vm.NavigateToGamesCommand.Execute(null);

        recorder.WasRaised(nameof(MainViewModel.IsHomeActive)).ShouldBeTrue();
        recorder.WasRaised(nameof(MainViewModel.IsGamesActive)).ShouldBeTrue();
        recorder.WasRaised(nameof(MainViewModel.IsLibraryActive)).ShouldBeTrue();
        recorder.WasRaised(nameof(MainViewModel.IsSettingsActive)).ShouldBeTrue();
    }

    [Fact]
    public async Task CurrentViewModel_DirectChange_UpdatesLocalizedTitle()
    {
        var vm = await CreateSutAsync();

        vm.CurrentViewModel = _library;

        vm.CurrentTitle.ShouldBe(_settings.Strings.TitleLibrary);
    }

    [Fact]
    public async Task RefreshDataCommand_CanExecute_ReturnsFalseWhileGlobalIsDownloading()
    {
        var vm = await CreateSutAsync();

        _global.IsDownloading = true;

        vm.RefreshDataCommand.CanExecute(null).ShouldBeFalse();
    }

    [Fact]
    public async Task MaintenanceEnding_ReloadsTheCatalogue()
    {
        _contentService.IsServerActionBlockedAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(true);
        var vm = await CreateSutAsync();

        await EndMaintenanceAsync();

        vm.IsOfflineMode.ShouldBeFalse();
        await _contentService.Received(1).GetGamesAsync(Arg.Any<bool>());
    }

    [Fact]
    public async Task MaintenanceEnding_WhileDownloading_KeepsTheCatalogue()
    {
        _contentService.IsServerActionBlockedAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(true);
        await CreateSutAsync();
        _global.IsDownloading = true;

        await EndMaintenanceAsync();

        await _contentService.DidNotReceive().GetGamesAsync(Arg.Any<bool>());
    }

    [Fact]
    public async Task HomeRefresh_WithoutMaintenance_DoesNotReloadTheCatalogue()
    {
        await CreateSutAsync();

        await EndMaintenanceAsync();

        await _contentService.DidNotReceive().GetGamesAsync(Arg.Any<bool>());
    }

    [Fact]
    public async Task DownloadDirectoryChange_RefreshesLibraryAndInstalledGames()
    {
        await CreateSutAsync();
        _contentService.ClearReceivedCalls();
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Other folder game")]);

        _settings.DownloadDirectory = Path.Combine(Path.GetTempPath(), "LostieLauncherTests-other-folder");

        await _contentService.Received(1).GetGamesAsync(Arg.Any<bool>());
        _games.InstalledGames.Single().Nombre.ShouldBe("Other folder game");
    }

    [Fact]
    public async Task DownloadDirectoryChange_WithASlowCatalogue_ReplacesTheGamesOfTheOldFolderAtOnce()
    {
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Old folder game")]);
        await CreateSutAsync();
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(new TaskCompletionSource<CatalogueResult>().Task);
        var newFolder = new TaskCompletionSource<List<LocalGameInfo>>();
        _contentService.GetLocalGamesAsync().Returns(newFolder.Task);

        _settings.DownloadDirectory = Path.Combine(Path.GetTempPath(), "LostieLauncherTests-other-folder");
        var whileReading = (_games.InstalledGames.Count, _games.IsLoading, _games.IsEmpty);
        newFolder.SetResult([TestData.LocalGame(name: "New folder game")]);
        await WaitUntilAsync(() => !_games.IsLoading);

        whileReading.ShouldBe((0, true, false));
        _games.InstalledGames.Single().Nombre.ShouldBe("New folder game");
        _library.IsLoading.ShouldBeTrue();
    }

    [Fact]
    public async Task DownloadDirectoryChange_WhileTheOldFolderIsBeingRead_DoesNotShowItsGames()
    {
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Old folder game")]);
        await CreateSutAsync();
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(new TaskCompletionSource<CatalogueResult>().Task);
        var oldFolder = new TaskCompletionSource<List<LocalGameInfo>>();
        _contentService.GetLocalGamesAsync().Returns(oldFolder.Task, Task.FromResult<List<LocalGameInfo>>([TestData.LocalGame(name: "New folder game")]));
        var shown = new List<string>();
        _games.PropertyChanged += (_, _) => shown.AddRange(_games.InstalledGames.Select(game => game.Nombre));
        var refresh = _games.RefreshAsync();

        _settings.DownloadDirectory = Path.Combine(Path.GetTempPath(), "LostieLauncherTests-other-folder");
        var whileReading = (_games.InstalledGames.Count, _games.IsLoading, _games.IsEmpty);
        shown.Clear();
        oldFolder.SetResult([TestData.LocalGame(name: "Old folder game")]);
        await refresh;

        whileReading.ShouldBe((0, true, false));
        shown.Distinct().ShouldBe(["New folder game"]);
    }

    [Fact]
    public async Task RefreshDataCommand_WithASlowCatalogue_KeepsTheInstalledGamesVisible()
    {
        var local = TestData.LocalGame(name: "Demo", id: Guid.NewGuid());
        _contentService.GetLocalGamesAsync().Returns([local]);
        var vm = await CreateSutAsync();
        var card = _games.InstalledGames.Single();
        var catalogue = new TaskCompletionSource<CatalogueResult>();
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(catalogue.Task);
        using var recorder = new PropertyChangedRecorder(_games);

        var refresh = vm.RefreshDataCommand.ExecuteAsync(null);
        var visibleWhileWaiting = _games.IsListVisible;
        catalogue.SetResult(CatalogueResult.Loaded([TestData.Game(name: "Demo", version: "2.0.0", id: local.Id)]));
        await refresh;

        visibleWhileWaiting.ShouldBeTrue();
        _games.InstalledGames.ShouldBe([card]);
        card.HasUpdate.ShouldBeTrue();
        recorder.Changes.ShouldBeEmpty();
    }

    [Fact]
    public async Task RefreshDataCommand_CanExecute_ReturnsTrueWhenIdle()
    {
        var vm = await CreateSutAsync();

        vm.RefreshDataCommand.CanExecute(null).ShouldBeTrue();
    }

    [Fact]
    public async Task RefreshDataCommand_WhenNavigating_ReevaluatesCanExecute()
    {
        var vm = await CreateSutAsync();
        var states = new List<bool>();
        vm.RefreshDataCommand.CanExecuteChanged += (_, _) => states.Add(vm.RefreshDataCommand.CanExecute(null));

        vm.NavigateToFaqsCommand.Execute(null);
        vm.NavigateToGamesCommand.Execute(null);
        vm.NavigateToSettingsCommand.Execute(null);
        vm.NavigateToLibraryCommand.Execute(null);

        states.ShouldBe([false, true, false, true]);
    }

    [Fact]
    public async Task BackgroundRefresh_WhenCatalogueIsStale_RetriesCatalogueAndRefreshesMyGames()
    {
        var id = Guid.NewGuid();
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Failed());
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)]);
        var vm = await CreateSutAsync(TimeSpan.FromMilliseconds(20));

        try
        {
            _library.IsContentStale.ShouldBeTrue();
            _games.InstalledGames.Single().HasUpdate.ShouldBeFalse();

            var recovered = new TaskCompletionSource();
            _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(_ =>
            {
                recovered.TrySetResult();
                return Task.FromResult(CatalogueResult.Loaded([TestData.Game(name: "Demo", version: "2.0.0", id: id, logo: "/logos/demo.png")]));
            });

            await recovered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await WaitUntilAsync(() => !_library.IsContentStale && _games.InstalledGames.Single().HasUpdate);

            _library.Games.ShouldHaveSingleItem();
            _games.InstalledGames.Single().Logo.ShouldBe("/logos/demo.png");
            _games.InstalledGames.Single().HasUpdate.ShouldBeTrue();
        }
        finally
        {
            await DisposeHomeAsync();
        }
    }

    [Fact]
    public async Task BackgroundRefresh_WhenCatalogueIsFresh_DoesNotReloadCatalogue()
    {
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([TestData.Game(name: "Demo")]));
        await CreateSutAsync(TimeSpan.FromMilliseconds(20));

        try
        {
            _contentService.ClearReceivedCalls();
            var ticked = new TaskCompletionSource();
            _home.BackgroundRefreshCompleted += () => ticked.TrySetResult();

            await ticked.Task.WaitAsync(TimeSpan.FromSeconds(5));

            await _contentService.DidNotReceive().GetGamesAsync(Arg.Any<bool>());
        }
        finally
        {
            await DisposeHomeAsync();
        }
    }

    [Fact]
    public async Task BackgroundRefresh_WhenCatalogueIsStaleAndDownloading_DoesNotReloadCatalogue()
    {
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Failed());
        await CreateSutAsync(TimeSpan.FromMilliseconds(20));

        try
        {
            _global.IsDownloading = true;
            _contentService.ClearReceivedCalls();
            var ticked = new TaskCompletionSource();
            _home.BackgroundRefreshCompleted += () => ticked.TrySetResult();

            await ticked.Task.WaitAsync(TimeSpan.FromSeconds(5));

            await _contentService.DidNotReceive().GetGamesAsync(Arg.Any<bool>());
        }
        finally
        {
            await DisposeHomeAsync();
        }
    }

    [Fact]
    public async Task BackgroundRefresh_WhenCatalogueRetryStillFails_DoesNotRefreshMyGames()
    {
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Failed());
        await CreateSutAsync(TimeSpan.FromMilliseconds(20));

        try
        {
            _contentService.ClearReceivedCalls();
            var retried = new TaskCompletionSource();
            _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(_ =>
            {
                retried.TrySetResult();
                return Task.FromResult(CatalogueResult.Failed());
            });

            await retried.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await DisposeHomeAsync();

            await _contentService.Received(1).GetLocalGamesAsync();
        }
        finally
        {
            await DisposeHomeAsync();
        }
    }

    [Fact]
    public async Task LibraryRetry_WhenMaintenanceEnds_ClearsOfflineModeImmediatelyAndRefreshesMyGames()
    {
        var id = Guid.NewGuid();
        _contentService.IsServerActionBlockedAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(true);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Blocked());
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)]);
        var vm = await CreateSutAsync();
        vm.IsOfflineMode.ShouldBeTrue();
        _library.IsOfflineMode.ShouldBeTrue();

        _contentService.IsServerActionBlockedAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(false);
        _contentService.GetGamesAsync(true).Returns(CatalogueResult.Loaded([TestData.Game(name: "Demo", version: "2.0.0", id: id, logo: "/logos/demo.png")]));

        await _library.RetryCommand.ExecuteAsync(null);
        await WaitUntilAsync(() => _games.InstalledGames.Single().HasUpdate);

        vm.IsOfflineMode.ShouldBeFalse();
        _home.IsOfflineMode.ShouldBeFalse();
        _library.IsOfflineMode.ShouldBeFalse();
        _games.InstalledGames.Single().Logo.ShouldBe("/logos/demo.png");
    }

    [Fact]
    public async Task LibraryBlockedAction_WhenMaintenanceStarts_SetsMainAndHomeOfflineModeImmediately()
    {
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([TestData.Game(name: "Alpha")]));
        var vm = await CreateSutAsync();
        vm.IsOfflineMode.ShouldBeFalse();

        _contentService.IsServerActionBlockedAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(true);
        await _library.StartDownloadCommand.ExecuteAsync(new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip"));

        vm.IsOfflineMode.ShouldBeTrue();
        _home.IsOfflineMode.ShouldBeTrue();
        _library.IsOfflineMode.ShouldBeTrue();
        _messageDialog.ReceivedCalls().ShouldHaveSingleItem();
        _messageDialog.Received(1).Show(_settings.Strings.ServerActionsUnavailableTitle,
            _settings.Strings.ServerActionsUnavailableMessage, MessageDialogIcon.Information);
    }

    [Fact]
    public async Task RefreshDataCommand_WhenMaintenanceEnds_ReloadsCatalogueOnceWithoutDuplicateTrigger()
    {
        _contentService.IsServerActionBlockedAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(true);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Blocked());
        var vm = await CreateSutAsync();
        _contentService.ClearReceivedCalls();

        _contentService.IsServerActionBlockedAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(false);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([TestData.Game(name: "Alpha")]));

        await vm.RefreshDataCommand.ExecuteAsync(null);

        vm.IsOfflineMode.ShouldBeFalse();
        await _contentService.Received(1).GetGamesAsync(Arg.Any<bool>());
    }

    private async Task DisposeHomeAsync()
    {
        _home.Dispose();
        await _home.BackgroundRefreshTask.WaitAsync(TimeSpan.FromSeconds(5));
    }

    private static async Task WaitUntilAsync(Func<bool> predicate, int timeoutMs = 5000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (!predicate())
        {
            if (DateTime.UtcNow >= deadline) throw new TimeoutException("Condition was not met before timeout.");
            await Task.Delay(15);
        }
    }
}
