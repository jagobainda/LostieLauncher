using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.ViewModels;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

namespace LostieLauncher.Tests.ViewModels;

[Collection(AvaloniaCollection.Name)]
public class GamesViewModelTests : IDisposable
{
    private readonly TempDirectoryFixture _gamesRoot = new("games-view-model");
    private readonly IContentService _contentService = Substitute.For<IContentService>();
    private readonly ISettingsService _settingsService = Substitute.For<ISettingsService>();
    private readonly IDownloadService _downloadService = Substitute.For<IDownloadService>();
    private readonly IDownloadLocationService _downloadLocationService = Substitute.For<IDownloadLocationService>();
    private readonly IInstalledGameManifestStore _manifestStore = Substitute.For<IInstalledGameManifestStore>();
    private readonly IMessageDialog _messageDialog = Substitute.For<IMessageDialog>();
    private readonly ILibraryDialogs _libraryDialogs = Substitute.For<ILibraryDialogs>();
    private readonly INetworkCostService _networkCostService = Substitute.For<INetworkCostService>();
    private readonly DownloadOptions _downloadOptions = new(BaseUrl: "https://download.test");
    private readonly IUiDispatcher _uiDispatcher = new SynchronousUiDispatcher();
    private readonly IMainWindowState _mainWindowState = Substitute.For<IMainWindowState>();
    private readonly GlobalViewModel _globalViewModel = new(new SynchronousUiDispatcher());

    public GamesViewModelTests(AvaloniaApplicationFixture _)
    {
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([]));
        _contentService.GetLocalGamesAsync().Returns([]);
        _contentService.GetAllPlaytimesAsync().Returns(new Dictionary<Guid, int>());
        _contentService.GetGameDirectory(Arg.Any<string>()).Returns(ci => _gamesRoot.Combine(ci.Arg<string>()));
        _downloadLocationService.Probe(Arg.Any<string>()).Returns(ci => DirectoryProbeResult.Usable(ci.Arg<string>()));
        _networkCostService.GetInternetConnectionCost().Returns(NetworkCost.Unmetered);
    }

    public void Dispose()
    {
        _gamesRoot.Dispose();
        GC.SuppressFinalize(this);
    }

    private LibraryViewModel CreateLibrary() =>
        new(_contentService, _settingsService, _downloadService, _globalViewModel, _downloadOptions,
            _downloadLocationService, Substitute.For<IDownloadLocationNotifier>(), _manifestStore, _messageDialog, _libraryDialogs);

    private static SettingsViewModel InitEnglishStrings(bool autoUpdate = false) =>
        TestData.SettingsViewModel(new AppSettings { Language = AppLanguage.Eng, AutoUpdate = autoUpdate });

    private async Task<GamesViewModel> CreateSutAsync(TimeSpan? uninstallDeparture = null)
    {
        var library = CreateLibrary();
        await library.LibraryLoadedTask;
        var sut = new GamesViewModel(_contentService, library, _globalViewModel, _manifestStore, _networkCostService, _messageDialog, _uiDispatcher, _mainWindowState, uninstallDeparture ?? TimeSpan.Zero);
        await sut.RefreshAsync();
        return sut;
    }

    [Fact]
    public async Task Constructor_WithNoLocalGames_LeavesInstalledListEmpty()
    {
        var vm = await CreateSutAsync();

        vm.InstalledGames.ShouldBeEmpty();
        vm.IsLoading.ShouldBeFalse();
        vm.IsEmpty.ShouldBeTrue();
        vm.IsListVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task LoadInstalledGames_PopulatesEntriesFromLocalRegistry()
    {
        var id = Guid.NewGuid();
        _contentService.GetLocalGamesAsync().Returns([
            TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)
        ]);
        _contentService.GetAllPlaytimesAsync().Returns(new Dictionary<Guid, int> { [id] = 15 });

        var vm = await CreateSutAsync();

        var installed = vm.InstalledGames.Single();
        installed.Nombre.ShouldBe("Demo");
        installed.InstalledVersion.ShouldBe("1.0.0");
        installed.PlaytimeMinutes.ShouldBe(15);
    }

    [Fact]
    public async Task LoadInstalledGames_WhenOneGameHasInvalidName_StillLoadsTheOthers()
    {
        _contentService.GetLocalGamesAsync().Returns([
            TestData.LocalGame(name: "Good", version: "1.0.0", id: Guid.NewGuid()),
            TestData.LocalGame(name: "..\\evil", version: "1.0.0", id: Guid.NewGuid()),
        ]);
        _contentService.GetGameDirectory("..\\evil")
            .Returns(_ => throw new InvalidOperationException("escapes the games root"));

        var vm = await CreateSutAsync();

        vm.InstalledGames.Count.ShouldBe(2);
        vm.InstalledGames.Single(g => g.Nombre == "..\\evil").HasHelpFolder.ShouldBeFalse();
    }

    [Fact]
    public async Task LoadInstalledGames_WhenRemoteVersionIsNewer_FlagsHasUpdate()
    {
        var id = Guid.NewGuid();
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Demo", version: "2.0.0", id: id)
        ]));
        _contentService.GetLocalGamesAsync().Returns([
            TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)
        ]);

        var vm = await CreateSutAsync();

        var installed = vm.InstalledGames.Single();
        installed.HasUpdate.ShouldBeTrue();
        installed.UpdateVersion.ShouldBe("2.0.0");
    }

    [Fact]
    public async Task LoadInstalledGames_WhenRemoteAndLocalVersionsMatch_DoesNotFlagUpdate()
    {
        var id = Guid.NewGuid();
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Demo", version: "1.0.0", id: id)
        ]));
        _contentService.GetLocalGamesAsync().Returns([
            TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)
        ]);

        var vm = await CreateSutAsync();

        var installed = vm.InstalledGames.Single();
        installed.HasUpdate.ShouldBeFalse();
        installed.UpdateVersion.ShouldBeEmpty();
    }

    [Fact]
    public async Task BuildInstalledGameInfo_PopulatesPlaytimeAndHelpFolder_ForAFreshlyInstalledCard()
    {
        var id = Guid.NewGuid();
        Directory.CreateDirectory(_gamesRoot.Combine("Demo", "ayuda"));
        var vm = await CreateSutAsync();
        var local = TestData.LocalGame(name: "Demo", version: "1.0.0", id: id);
        var playtimes = new Dictionary<Guid, int> { [id] = 42 };

        var info = vm.BuildInstalledGameInfo(local, playtimes);

        info.PlaytimeMinutes.ShouldBe(42);
        info.HasHelpFolder.ShouldBeTrue();
        info.Nombre.ShouldBe("Demo");
        info.InstalledVersion.ShouldBe("1.0.0");
    }

    [Fact]
    public async Task BuildInstalledGameInfo_WhenNoPlaytimeRecorded_LeavesPlaytimeAtZero()
    {
        var vm = await CreateSutAsync();
        var local = TestData.LocalGame(name: "Demo", id: Guid.NewGuid());

        var info = vm.BuildInstalledGameInfo(local, new Dictionary<Guid, int>());

        info.PlaytimeMinutes.ShouldBe(0);
        info.HasHelpFolder.ShouldBeFalse();
    }

    [Fact]
    public async Task BuildInstalledGameInfo_DerivesUpdateFlagFromRemoteCatalog()
    {
        var id = Guid.NewGuid();
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([TestData.Game(name: "Demo", version: "2.0.0", id: id)]));
        var vm = await CreateSutAsync();
        var local = TestData.LocalGame(name: "Demo", version: "1.0.0", id: id);

        var info = vm.BuildInstalledGameInfo(local, new Dictionary<Guid, int>());

        info.HasUpdate.ShouldBeTrue();
        info.UpdateVersion.ShouldBe("2.0.0");
    }

    [Fact]
    public async Task NavigateToLibraryCommand_WhenExecuted_RaisesNavigateToLibraryRequested()
    {
        var vm = await CreateSutAsync();
        var raised = false;
        vm.NavigateToLibraryRequested += () => raised = true;

        vm.NavigateToLibraryCommand.Execute(null);

        raised.ShouldBeTrue();
    }

    [Fact]
    public async Task RefreshAsync_RecomputesInstalledList_FromContentService()
    {
        var vm = await CreateSutAsync();
        _contentService.ClearReceivedCalls();

        await vm.RefreshAsync();

        await _contentService.Received(1).GetLocalGamesAsync();
    }

    [Fact]
    public async Task RecordPlaySessionAsync_WhenMinutesPositive_PersistsPlaytimeForTheGame()
    {
        var vm = await CreateSutAsync();
        _contentService.ClearReceivedCalls();
        var id = Guid.NewGuid();

        await vm.RecordPlaySessionAsync(id, minutes: 25);

        await _contentService.Received(1).AddPlaytimeAsync(id, 25);
    }

    [Fact]
    public async Task RecordPlaySessionAsync_WhenMinutesIsZero_DoesNotPersistAnything()
    {
        var vm = await CreateSutAsync();
        _contentService.ClearReceivedCalls();

        await vm.RecordPlaySessionAsync(Guid.NewGuid(), minutes: 0);

        await _contentService.DidNotReceive().AddPlaytimeAsync(Arg.Any<Guid>(), Arg.Any<int>());
    }

    [Fact]
    public async Task RecordPlaySessionAsync_WhenGameIdIsEmpty_DoesNotPersistAnything()
    {
        var vm = await CreateSutAsync();
        _contentService.ClearReceivedCalls();

        await vm.RecordPlaySessionAsync(Guid.Empty, minutes: 30);

        await _contentService.DidNotReceive().AddPlaytimeAsync(Arg.Any<Guid>(), Arg.Any<int>());
    }

    [Fact]
    public async Task Dispose_UnsubscribesFromLibraryGameInstalled()
    {
        var library = CreateLibrary();
        await library.LibraryLoadedTask;
        var sut = new GamesViewModel(_contentService, library, _globalViewModel, _manifestStore, _networkCostService, _messageDialog, _uiDispatcher, _mainWindowState);
        await sut.RefreshAsync();
        GetGameInstalledSubscriberCount(library).ShouldBe(1);

        sut.Dispose();

        GetGameInstalledSubscriberCount(library).ShouldBe(0);
    }

    [Fact]
    public async Task OpenHelpFolder_WhenGameDirectoryDoesNotExist_DoesNotThrow()
    {
        var vm = await CreateSutAsync();
        _contentService.ClearReceivedCalls();

        var act = () => vm.OpenHelpFolderCommand.Execute("MissingGame");

        Should.NotThrow(act);
        _contentService.Received(1).GetGameDirectory("MissingGame");
    }

    [Fact]
    public async Task OpenHelpFolder_WhenGameDirectoryDoesNotExist_DoesNotEnumerateDirectories()
    {
        var vm = await CreateSutAsync();

        Directory.Exists(_gamesRoot.Combine("DeletedGame")).ShouldBeFalse();

        vm.OpenHelpFolderCommand.Execute("DeletedGame");

        _contentService.Received(1).GetGameDirectory("DeletedGame");
    }

    [Fact]
    public async Task OpenHelpFolder_WithValidDirectoryButNoHelpSubfolder_DoesNotThrow()
    {
        Directory.CreateDirectory(_gamesRoot.Combine("NoHelp"));
        var vm = await CreateSutAsync();

        var act = () => vm.OpenHelpFolderCommand.Execute("NoHelp");

        Should.NotThrow(act);
    }

    [Fact]
    public async Task Dispose_WhenCalledTwice_DoesNotThrow()
    {
        var sut = await CreateSutAsync();

        sut.Dispose();
        var act = sut.Dispose;

        Should.NotThrow(act);
    }

    [Fact]
    public async Task GameInstalled_WhenRaised_AddsTheGameToTheInstalledList()
    {
        var library = CreateLibrary();
        await library.LibraryLoadedTask;
        using var sut = new GamesViewModel(_contentService, library, _globalViewModel, _manifestStore, _networkCostService, _messageDialog, _uiDispatcher, _mainWindowState);
        await sut.RefreshAsync();

        GetGameInstalledHandler(library).ShouldNotBeNull().Invoke("Demo", "1.0.0", null);

        sut.InstalledGames.Single().Nombre.ShouldBe("Demo");
    }

    private static int GetGameInstalledSubscriberCount(LibraryViewModel library) =>
        GetGameInstalledHandler(library)?.GetInvocationList().Length ?? 0;

    private static Action<string, string, string?>? GetGameInstalledHandler(LibraryViewModel library)
    {
        var field = typeof(LibraryViewModel).GetField("GameInstalled", BindingFlags.Instance | BindingFlags.NonPublic);
        return field?.GetValue(library) as Action<string, string, string?>;
    }

    [Fact]
    public async Task TrackPlaySession_WhileTheGameIsRunning_MarksItAsRunning()
    {
        var vm = await CreateSutAsync();
        using var process = TestProcess.StartBlocking();

        try
        {
            vm.TrackPlaySession(process, "Demo", Guid.Empty, DateTime.UtcNow);

            _globalViewModel.ActivePlaySessions.ShouldBe(1);
            _globalViewModel.IsGameRunning.ShouldBeTrue();
        }
        finally
        {
            process.Kill();
        }
    }

    [Fact]
    public async Task TrackPlaySession_WhenTheGameProcessExits_ClosesTheSession()
    {
        var vm = await CreateSutAsync();
        using var process = TestProcess.StartBlocking();
        vm.TrackPlaySession(process, "Demo", Guid.Empty, DateTime.UtcNow);
        _globalViewModel.IsGameRunning.ShouldBeTrue();

        process.Kill();

        await WaitUntilAsync(() => !_globalViewModel.IsGameRunning);
        _globalViewModel.ActivePlaySessions.ShouldBe(0);
    }

    [Fact]
    public async Task TrackPlaySession_WhenTheProcessHasAlreadyExited_DoesNotLeaveTheSessionOpen()
    {
        var vm = await CreateSutAsync();
        using var process = TestProcess.StartBlocking();
        process.Kill();
        await process.WaitForExitAsync();

        vm.TrackPlaySession(process, "Demo", Guid.Empty, DateTime.UtcNow);

        await WaitUntilAsync(() => !_globalViewModel.IsGameRunning);
        _globalViewModel.ActivePlaySessions.ShouldBe(0);
    }

    [Fact]
    public async Task TrackPlaySession_WhenTheGameExits_AddsThePlaytimeAndRestoresTheMainWindow()
    {
        var id = Guid.NewGuid();
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)]);
        var vm = await CreateSutAsync();
        var installed = vm.InstalledGames.Single();
        var restored = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _mainWindowState.When(state => state.Restore()).Do(_ => restored.TrySetResult());
        using var process = TestProcess.StartBlocking();
        vm.TrackPlaySession(process, "Demo", id, DateTime.UnixEpoch);

        process.Kill();

        await restored.Task.WaitAsync(TimeSpan.FromSeconds(10));
        installed.PlaytimeMinutes.ShouldBeGreaterThan(0);
        await _contentService.Received(1).AddPlaytimeAsync(id, installed.PlaytimeMinutes);
        _mainWindowState.Received(1).Restore();
        _mainWindowState.DidNotReceive().Minimize();
    }

    [Fact]
    public async Task PlayCommand_WhenTheGameStarts_MinimizesTheMainWindow()
    {
        InitEnglishStrings();
        using var temp = new TempDirectoryFixture("play-minimize");
        using var process = TestProcess.StartBlocking();
        var (vm, _, _, _) = await InstallGameWithRealServicesAsync(temp, process);

        try
        {
            vm.PlayCommand.Execute("Demo");

            _mainWindowState.Received(1).Minimize();
            _mainWindowState.DidNotReceive().Restore();
        }
        finally
        {
            process.Kill();
        }
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);

        while (!condition() && DateTime.UtcNow < deadline) await Task.Delay(25);

        condition().ShouldBeTrue("Timed out waiting for the play session to close.");
    }

    private async Task<(GamesViewModel Vm, string GameDir)> CreateSutWithInstalledGameAsync(TempDirectoryFixture temp, bool readOnlyDirectory = false)
    {
        var gameDir = temp.Combine("Demo");
        Directory.CreateDirectory(Path.Combine(gameDir, "Data"));
        File.WriteAllText(Path.Combine(gameDir, "Game.exe"), "binary");
        File.WriteAllText(Path.Combine(gameDir, "Data", "save.dat"), "data");

        if (readOnlyDirectory)
        {
            var blocked = Path.Combine(gameDir, "Animations", "Beat_Up_hit_2");
            Directory.CreateDirectory(blocked);
            File.WriteAllText(Path.Combine(blocked, "frame.png"), "pixels");
            File.SetAttributes(blocked, File.GetAttributes(blocked) | FileAttributes.ReadOnly);
        }

        _contentService.GetGameDirectory("Demo").Returns(gameDir);
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", version: "1.0.0", id: Guid.NewGuid())]);

        return (await CreateSutAsync(), gameDir);
    }

    [Fact]
    public async Task UninstallCoreAsync_WithAReadOnlyDirectoryInTheGameFolder_DeletesEverythingAndUnregisters()
    {
        using var temp = new TempDirectoryFixture("uninstall-readonly");
        var (vm, gameDir) = await CreateSutWithInstalledGameAsync(temp, readOnlyDirectory: true);

        var result = await vm.UninstallCoreAsync("Demo");

        result.Outcome.ShouldBe(UninstallOutcome.Completed);
        Directory.Exists(gameDir).ShouldBeFalse();
        await _contentService.Received(1).RemoveGameRegistryAsync("Demo");
        vm.InstalledGames.ShouldBeEmpty();
    }

    [Fact]
    public async Task UninstallCoreAsync_WhenDeletionIsBlocked_UnregistersAnywayAndNamesTheLeftoverPath()
    {
        using var temp = new TempDirectoryFixture("uninstall-blocked");
        var (vm, gameDir) = await CreateSutWithInstalledGameAsync(temp);
        var locked = Path.Combine(gameDir, "Data", "save.dat");
        using var handle = new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.None);

        var result = await vm.UninstallCoreAsync("Demo");

        result.Outcome.ShouldBe(UninstallOutcome.FilesLeftBehind);
        result.BlockingPath.ShouldBe(locked);
        await _contentService.Received(1).RemoveGameRegistryAsync("Demo");
        vm.InstalledGames.ShouldBeEmpty();
        vm.IsEmpty.ShouldBeTrue();
    }

    [Fact]
    public async Task UninstallCoreAsync_WhenTheGameFolderIsMissing_CleansUpTheStaleEntry()
    {
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", version: "1.0.0", id: Guid.NewGuid())]);
        var vm = await CreateSutAsync();

        var result = await vm.UninstallCoreAsync("Demo");

        result.Outcome.ShouldBe(UninstallOutcome.FilesNotFound);
        result.BlockingPath.ShouldBeNull();
        await _contentService.Received(1).RemoveGameRegistryAsync("Demo");
        vm.InstalledGames.ShouldBeEmpty();
    }

    [Fact]
    public async Task UninstallCoreAsync_WhileTheGameIsRunning_RefusesWithoutTouchingAnything()
    {
        using var temp = new TempDirectoryFixture("uninstall-running");
        var (vm, gameDir) = await CreateSutWithInstalledGameAsync(temp);
        using var process = TestProcess.StartBlocking();
        vm.TrackPlaySession(process, "Demo", Guid.Empty, DateTime.UtcNow);

        try
        {
            var result = await vm.UninstallCoreAsync("Demo");

            result.Outcome.ShouldBe(UninstallOutcome.GameRunning);
            Directory.Exists(gameDir).ShouldBeTrue();
            File.Exists(Path.Combine(gameDir, "Game.exe")).ShouldBeTrue();
            await _contentService.DidNotReceive().RemoveGameRegistryAsync(Arg.Any<string>());
            vm.InstalledGames.Count.ShouldBe(1);
        }
        finally
        {
            process.Kill();
        }
    }

    [Fact]
    public async Task UninstallCoreAsync_AfterTheGameHasExited_UninstallsNormally()
    {
        using var temp = new TempDirectoryFixture("uninstall-after-exit");
        var (vm, gameDir) = await CreateSutWithInstalledGameAsync(temp);
        using var process = TestProcess.StartBlocking();
        vm.TrackPlaySession(process, "Demo", Guid.Empty, DateTime.UtcNow);
        process.Kill();
        await WaitUntilAsync(() => vm.GetRunningSignal("Demo") == GameRunningSignal.NotRunning);

        var result = await vm.UninstallCoreAsync("Demo");

        result.Outcome.ShouldBe(UninstallOutcome.Completed);
        Directory.Exists(gameDir).ShouldBeFalse();
        await _contentService.Received(1).RemoveGameRegistryAsync("Demo");
    }

    [Fact]
    public async Task GetRunningSignal_WhenTheExecutableIsHeldOpen_ReportsTheWeakerSignal()
    {
        using var temp = new TempDirectoryFixture("uninstall-locked-exe");
        var (vm, gameDir) = await CreateSutWithInstalledGameAsync(temp);
        vm.GetRunningSignal("Demo").ShouldBe(GameRunningSignal.NotRunning);

        using var handle = new FileStream(Path.Combine(gameDir, "Game.exe"), FileMode.Open, FileAccess.Read, FileShare.Read);

        vm.GetRunningSignal("Demo").ShouldBe(GameRunningSignal.ExecutableLocked);
    }

    [Fact]
    public async Task UninstallCoreAsync_WhenOnlyTheExecutableIsLocked_DoesNotRefuse()
    {
        using var temp = new TempDirectoryFixture("uninstall-locked-exe-core");
        var (vm, gameDir) = await CreateSutWithInstalledGameAsync(temp);
        var exePath = Path.Combine(gameDir, "Game.exe");
        using var handle = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.Read);

        var result = await vm.UninstallCoreAsync("Demo");

        result.Outcome.ShouldNotBe(UninstallOutcome.GameRunning);
        result.BlockingPath.ShouldBe(exePath);
        Directory.Exists(Path.Combine(gameDir, "Data")).ShouldBeFalse();
    }

    [Fact]
    public async Task UninstallCoreAsync_KeepsTheDepartingCardListedUntilItsAnimationEnds()
    {
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", version: "1.0.0", id: Guid.NewGuid())]);
        var vm = await CreateSutAsync(uninstallDeparture: Timeout.InfiniteTimeSpan);
        var game = vm.InstalledGames.Single();

        _ = vm.UninstallCoreAsync("Demo");

        game.IsDeparting.ShouldBeTrue();
        game.IsUninstalling.ShouldBeTrue();
        vm.InstalledGames.ShouldContain(game);
    }

    [Fact]
    public async Task UninstallCoreAsync_WhenNothingCouldBeDeleted_KeepsTheGameRegistered()
    {
        using var temp = new TempDirectoryFixture("uninstall-nothing-deleted");
        var (vm, gameDir) = await CreateSutWithInstalledGameAsync(temp);
        var exePath = Path.Combine(gameDir, "Game.exe");
        using var handle = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var saveHandle = new FileStream(Path.Combine(gameDir, "Data", "save.dat"), FileMode.Open, FileAccess.Read, FileShare.Read);

        var result = await vm.UninstallCoreAsync("Demo");

        result.Outcome.ShouldBe(UninstallOutcome.NothingDeleted);
        result.BlockingPath.ShouldBe(exePath);
        File.Exists(exePath).ShouldBeTrue();
        File.Exists(Path.Combine(gameDir, "Data", "save.dat")).ShouldBeTrue();
        await _contentService.DidNotReceive().RemoveGameRegistryAsync(Arg.Any<string>());
        vm.InstalledGames.Count.ShouldBe(1);
        vm.InstalledGames[0].IsUninstalling.ShouldBeFalse();
    }

    [Theory]
    [InlineData(typeof(UnauthorizedAccessException))]
    [InlineData(typeof(JsonException))]
    public async Task UninstallCoreAsync_WhenRemoveGameRegistryFails_ReturnsRegistryUpdateFailedAndKeepsGameListed(Type exceptionType)
    {
        using var temp = new TempDirectoryFixture("uninstall-registry-fail");
        var id = Guid.NewGuid();
        var gameDir = temp.Combine("Demo");
        Directory.CreateDirectory(gameDir);
        File.WriteAllText(Path.Combine(gameDir, "Game.exe"), "binary");

        _contentService.GetGameDirectory("Demo").Returns(gameDir);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([TestData.Game(name: "Demo", version: "1.0.0", id: id)]));
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)]);
        _contentService.RemoveGameRegistryAsync("Demo")
            .Returns<Task>(_ => throw (Exception)Activator.CreateInstance(exceptionType)!);

        var library = CreateLibrary();
        await library.LibraryLoadedTask;
        library.Games.Single().DownloadStatus.ShouldBe(GameDownloadStatus.Downloaded);

        var vm = new GamesViewModel(_contentService, library, _globalViewModel, _manifestStore, _networkCostService, _messageDialog, _uiDispatcher, _mainWindowState, TimeSpan.Zero);
        await vm.RefreshAsync();

        var result = await vm.UninstallCoreAsync("Demo");

        result.Outcome.ShouldBe(UninstallOutcome.RegistryUpdateFailed);
        vm.InstalledGames.ShouldHaveSingleItem();
        vm.InstalledGames[0].Nombre.ShouldBe("Demo");
        vm.InstalledGames[0].IsUninstalling.ShouldBeFalse();
        library.Games.Single().DownloadStatus.ShouldBe(GameDownloadStatus.Downloaded);
    }

    [Fact]
    public async Task RefreshAsync_AfterFailedCatalogueRefresh_PreservesLogoAndUpdateBadge()
    {
        var id = Guid.NewGuid();
        var remote = TestData.Game(name: "Demo", version: "2.0.0", id: id, logo: "/logos/demo.png");
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([remote]));
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)]);

        var library = CreateLibrary();
        await library.LibraryLoadedTask;
        var vm = new GamesViewModel(_contentService, library, _globalViewModel, _manifestStore, _networkCostService, _messageDialog, _uiDispatcher, _mainWindowState, TimeSpan.Zero);
        await vm.RefreshAsync();

        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Failed());
        await library.RefreshAsync();
        await vm.RefreshAsync();

        var installed = vm.InstalledGames.Single();
        installed.Logo.ShouldBe("/logos/demo.png");
        installed.HasUpdate.ShouldBeTrue();
        installed.UpdateVersion.ShouldBe("2.0.0");
    }

    [Fact]
    public async Task BuildInstalledGameInfo_WhenMissingFromCatalogue_DisablesSpecialVersionSwitch()
    {
        var id = Guid.NewGuid();
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Failed());
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)]);

        var vm = await CreateSutAsync();
        var navigated = false;
        vm.NavigateToLibraryRequested += () => navigated = true;

        var installed = vm.InstalledGames.Single();
        installed.IsInCatalogue.ShouldBeFalse();
        installed.CanSwitchSpecialVersion.ShouldBeFalse();

        await vm.SwitchToSpecialVersionCommand.ExecuteAsync("Demo");

        navigated.ShouldBeFalse();
    }

    [Fact]
    public async Task BuildInstalledGameInfo_WhenPresentInCatalogue_AllowsSpecialVersionSwitchOnlyWhenIdle()
    {
        var id = Guid.NewGuid();
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Demo", version: "1.0.0", id: id)
        ]));
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)]);

        var vm = await CreateSutAsync();
        var installed = vm.InstalledGames.Single();

        installed.IsInCatalogue.ShouldBeTrue();
        installed.CanSwitchSpecialVersion.ShouldBeTrue();

        installed.IsUpdating = true;
        installed.CanSwitchSpecialVersion.ShouldBeFalse();

        installed.IsUpdating = false;
        installed.CanSwitchSpecialVersion.ShouldBeTrue();

        installed.IsUninstalling = true;
        installed.CanSwitchSpecialVersion.ShouldBeFalse();
    }

    [Fact]
    public async Task SwitchToSpecialVersionCommand_WhenAnotherDownloadIsActive_NavigatesToLibraryAndShowsBusyDialog()
    {
        var settings = InitEnglishStrings();

        var id = Guid.NewGuid();
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Demo", version: "1.0.0", id: id)
        ]));
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)]);

        var library = CreateLibrary();
        await library.LibraryLoadedTask;

        using var vm = new GamesViewModel(_contentService, library, _globalViewModel, _manifestStore, _networkCostService, _messageDialog, _uiDispatcher, _mainWindowState, TimeSpan.Zero);
        await vm.RefreshAsync();

        var navigated = false;
        vm.NavigateToLibraryRequested += () => navigated = true;
        _globalViewModel.IsDownloading = true;

        await vm.SwitchToSpecialVersionCommand.ExecuteAsync("Demo");

        navigated.ShouldBeTrue();
        _messageDialog.ReceivedCalls().ShouldHaveSingleItem();
        _messageDialog.Received(1).Show(settings.Strings.UpdateCheckBusyTitle, settings.Strings.SpecialVersionBusyMessage, MessageDialogIcon.Information);
    }

    [Fact]
    public async Task UninstallCoreAsync_WhileGameIsUpdating_RefusesWithoutDeletingOrUnregistering()
    {
        using var temp = new TempDirectoryFixture("uninstall-updating");
        var (vm, gameDir) = await CreateSutWithInstalledGameAsync(temp);
        vm.InstalledGames.Single().IsUpdating = true;

        var result = await vm.UninstallCoreAsync("Demo");

        result.Outcome.ShouldBe(UninstallOutcome.GameUpdating);
        Directory.Exists(gameDir).ShouldBeTrue();
        File.Exists(Path.Combine(gameDir, "Game.exe")).ShouldBeTrue();
        await _contentService.DidNotReceive().RemoveGameRegistryAsync(Arg.Any<string>());
        vm.InstalledGames.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task UninstallCoreAsync_WhileLibraryUpdateIsPaused_RefusesWithGameUpdating()
    {
        using var temp = new TempDirectoryFixture("uninstall-paused-update");
        var id = Guid.NewGuid();
        var gameDir = temp.Combine("Demo");
        Directory.CreateDirectory(gameDir);
        File.WriteAllText(Path.Combine(gameDir, "Game.exe"), "binary");

        _contentService.GetGameDirectory("Demo").Returns(gameDir);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([TestData.Game(name: "Demo", version: "2.0.0", id: id)]));
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)]);

        var library = CreateLibrary();
        await library.LibraryLoadedTask;
        using var vm = new GamesViewModel(_contentService, library, _globalViewModel, _manifestStore, _networkCostService, _messageDialog, _uiDispatcher, _mainWindowState, TimeSpan.Zero);
        await vm.RefreshAsync();

        library.Games.Single().DownloadStatus = GameDownloadStatus.Paused;

        var result = await vm.UninstallCoreAsync("Demo");

        result.Outcome.ShouldBe(UninstallOutcome.GameUpdating);
        Directory.Exists(gameDir).ShouldBeTrue();
        await _contentService.DidNotReceive().RemoveGameRegistryAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task UninstallCommand_WhenUserDeclines_DoesNotRemoveRegistryEntry()
    {
        var strings = InitEnglishStrings().Strings;
        using var root = new TempDirectoryFixture("uninstall-declined");
        _contentService.GetGameDirectory("Demo").Returns(root.Combine("Demo"));
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", version: "1.0.0")]);
        var message = string.Format(strings.UninstallConfirmMessage, "Demo");
        _messageDialog.Confirm(strings.UninstallConfirmTitle, message, MessageDialogIcon.Information).Returns(false);
        using var vm = await CreateSutAsync();
        await vm.InitialLoadTask;

        await vm.UninstallCommand.ExecuteAsync("Demo");

        _messageDialog.ReceivedCalls().ShouldHaveSingleItem();
        _messageDialog.Received(1).Confirm(strings.UninstallConfirmTitle, message, MessageDialogIcon.Information);
        await _contentService.DidNotReceive().RemoveGameRegistryAsync(Arg.Any<string>());
        vm.InstalledGames.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task UninstallCommand_WhileGameIsUpdating_DoesNotPromptOrDelete()
    {
        using var temp = new TempDirectoryFixture("uninstall-cmd-updating");
        var gameDir = temp.Combine("Demo");
        Directory.CreateDirectory(gameDir);
        File.WriteAllText(Path.Combine(gameDir, "Game.exe"), "binary");
        _contentService.GetGameDirectory("Demo").Returns(gameDir);
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", version: "1.0.0", id: Guid.NewGuid())]);

        using var vm = await CreateSutAsync();
        vm.InstalledGames.Single().IsUpdating = true;

        await vm.UninstallCommand.ExecuteAsync("Demo");

        _messageDialog.ReceivedCalls().ShouldBeEmpty();
        Directory.Exists(gameDir).ShouldBeTrue();
        await _contentService.DidNotReceive().RemoveGameRegistryAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task UpdateCommand_WhileGameIsRunning_RefusesWithoutNavigatingOrDownloading()
    {
        var settings = InitEnglishStrings();
        using var temp = new TempDirectoryFixture("update-running");
        var id = Guid.NewGuid();
        var gameDir = temp.Combine("Demo");
        Directory.CreateDirectory(gameDir);
        File.WriteAllText(Path.Combine(gameDir, "Game.exe"), "binary");

        _settingsService.GetGamesRootDirectory().Returns(temp.Path);
        _contentService.GetGameDirectory("Demo").Returns(gameDir);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Demo", version: "2.0.0", id: id)
        ]));
        _contentService.GetLocalGamesAsync().Returns([
            TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)
        ]);
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(DownloadResult.Cancelled()));

        using var vm = await CreateSutAsync();
        var navigated = false;
        vm.NavigateToLibraryRequested += () => navigated = true;

        using var process = TestProcess.StartBlocking();
        vm.TrackPlaySession(process, "Demo", id, DateTime.UtcNow);

        try
        {
            await vm.UpdateCommand.ExecuteAsync("Demo");

            navigated.ShouldBeFalse();
            _messageDialog.ReceivedCalls().ShouldHaveSingleItem();
            _messageDialog.Received(1).Show(settings.Strings.UninstallGameRunningTitle,
                string.Format(settings.Strings.UpdateGameRunningMessage, "Demo"), MessageDialogIcon.Error);
            await _downloadService.DidNotReceive().DownloadAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>());
        }
        finally
        {
            process.Kill();
        }
    }

    [Fact]
    public async Task UpdateCommand_WhenExecutableIsLockedAndUserDeclines_DoesNotNavigateOrDownload()
    {
        var settings = InitEnglishStrings();
        using var temp = new TempDirectoryFixture("update-locked-decline");
        var id = Guid.NewGuid();
        var gameDir = temp.Combine("Demo");
        Directory.CreateDirectory(gameDir);
        var exePath = Path.Combine(gameDir, "Game.exe");
        File.WriteAllText(exePath, "binary");

        _settingsService.GetGamesRootDirectory().Returns(temp.Path);
        _contentService.GetGameDirectory("Demo").Returns(gameDir);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Demo", version: "2.0.0", id: id)
        ]));
        _contentService.GetLocalGamesAsync().Returns([
            TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)
        ]);

        _messageDialog.Confirm(Arg.Any<string>(), Arg.Any<string>(), MessageDialogIcon.Error).Returns(false);
        using var vm = await CreateSutAsync();
        var navigated = false;
        vm.NavigateToLibraryRequested += () => navigated = true;

        using var handle = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.Read);

        await vm.UpdateCommand.ExecuteAsync("Demo");

        navigated.ShouldBeFalse();
        _messageDialog.ReceivedCalls().ShouldHaveSingleItem();
        _messageDialog.Received(1).Confirm(settings.Strings.UninstallGameRunningTitle,
            string.Format(settings.Strings.UpdateMaybeRunningMessage, "Demo"), MessageDialogIcon.Error);
        await _downloadService.DidNotReceive().DownloadAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateCommand_WhenExecutableIsLockedAndUserConfirms_PromptsOnceAndStartsDownload()
    {
        InitEnglishStrings();
        using var temp = new TempDirectoryFixture("update-locked-confirm");
        var id = Guid.NewGuid();
        var gameDir = temp.Combine("Demo");
        Directory.CreateDirectory(gameDir);
        var exePath = Path.Combine(gameDir, "Game.exe");
        File.WriteAllText(exePath, "binary");

        _settingsService.GetGamesRootDirectory().Returns(temp.Path);
        _contentService.GetGameDirectory("Demo").Returns(gameDir);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Demo", version: "2.0.0", id: id)
        ]));
        _contentService.GetLocalGamesAsync().Returns([
            TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)
        ]);
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(DownloadResult.Cancelled()));

        _messageDialog.Confirm(Arg.Any<string>(), Arg.Any<string>(), MessageDialogIcon.Error).Returns(true);
        using var vm = await CreateSutAsync();
        var navigated = false;
        vm.NavigateToLibraryRequested += () => navigated = true;

        using var handle = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.Read);

        await vm.UpdateCommand.ExecuteAsync("Demo");

        _messageDialog.ReceivedCalls().ShouldHaveSingleItem();
        _messageDialog.Received(1).Confirm(Arg.Any<string>(), Arg.Any<string>(), MessageDialogIcon.Error);
        navigated.ShouldBeTrue();
        await _downloadService.Received(1).DownloadAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SwitchToSpecialVersionCommand_WhileGameIsRunning_RefusesWithoutNavigating()
    {
        var settings = InitEnglishStrings();
        using var temp = new TempDirectoryFixture("switch-running");
        var id = Guid.NewGuid();
        var gameDir = temp.Combine("Demo");
        Directory.CreateDirectory(gameDir);
        File.WriteAllText(Path.Combine(gameDir, "Game.exe"), "binary");

        _contentService.GetGameDirectory("Demo").Returns(gameDir);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Demo", version: "1.0.0", id: id)
        ]));
        _contentService.GetLocalGamesAsync().Returns([
            TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)
        ]);

        using var vm = await CreateSutAsync();
        var navigated = false;
        vm.NavigateToLibraryRequested += () => navigated = true;

        using var process = TestProcess.StartBlocking();
        vm.TrackPlaySession(process, "Demo", id, DateTime.UtcNow);

        try
        {
            await vm.SwitchToSpecialVersionCommand.ExecuteAsync("Demo");

            navigated.ShouldBeFalse();
            _messageDialog.ReceivedCalls().ShouldHaveSingleItem();
            _messageDialog.Received(1).Show(settings.Strings.UninstallGameRunningTitle,
                string.Format(settings.Strings.SwitchSpecialVersionGameRunningMessage, "Demo"), MessageDialogIcon.Error);
        }
        finally
        {
            process.Kill();
        }
    }

    [Fact]
    public async Task SwitchToSpecialVersionCommand_WhenExecutableIsLockedAndUserDeclines_DoesNotNavigate()
    {
        var settings = InitEnglishStrings();
        using var temp = new TempDirectoryFixture("switch-locked-decline");
        var id = Guid.NewGuid();
        var gameDir = temp.Combine("Demo");
        Directory.CreateDirectory(gameDir);
        var exePath = Path.Combine(gameDir, "Game.exe");
        File.WriteAllText(exePath, "binary");

        _contentService.GetGameDirectory("Demo").Returns(gameDir);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Demo", version: "1.0.0", id: id)
        ]));
        _contentService.GetLocalGamesAsync().Returns([
            TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)
        ]);

        _messageDialog.Confirm(Arg.Any<string>(), Arg.Any<string>(), MessageDialogIcon.Error).Returns(false);
        using var vm = await CreateSutAsync();
        var navigated = false;
        vm.NavigateToLibraryRequested += () => navigated = true;

        using var handle = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.Read);

        await vm.SwitchToSpecialVersionCommand.ExecuteAsync("Demo");

        navigated.ShouldBeFalse();
        _messageDialog.ReceivedCalls().ShouldHaveSingleItem();
        _messageDialog.Received(1).Confirm(settings.Strings.UninstallGameRunningTitle,
            string.Format(settings.Strings.SwitchSpecialVersionMaybeRunningMessage, "Demo"), MessageDialogIcon.Error);
    }

    [Theory]
    [InlineData(NetworkCost.Metered, 0)]
    [InlineData(NetworkCost.Unknown, 0)]
    [InlineData(NetworkCost.Unmetered, 1)]
    public async Task AutoUpdateOnStartup_WithAvailableUpdate_OnlyDownloadsOnUnmeteredNetwork(NetworkCost cost, int expectedDownloads)
    {
        InitEnglishStrings(autoUpdate: true);
        using var temp = new TempDirectoryFixture("autoupdate-network-cost");
        _networkCostService.GetInternetConnectionCost().Returns(cost);
        ArrangeAvailableUpdate(temp.Path);
        var library = CreateLibrary();

        using var vm = new GamesViewModel(_contentService, library, _globalViewModel, _manifestStore, _networkCostService, _messageDialog, _uiDispatcher, _mainWindowState, TimeSpan.Zero);
        await vm.InitialLoadTask;

        vm.InstalledGames.Single().HasUpdate.ShouldBeTrue();
        await _downloadService.Received(expectedDownloads).DownloadAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AutoUpdateOnStartup_WhenQueuedGameIsUninstalled_SkipsItsDownload()
    {
        InitEnglishStrings(autoUpdate: true);
        using var temp = new TempDirectoryFixture("autoupdate-uninstalled");
        var first = TestData.Game(name: "First", version: "2.0.0");
        var second = TestData.Game(name: "Second", version: "2.0.0");
        Directory.CreateDirectory(temp.Combine(second.Nombre));
        _settingsService.GetGamesRootDirectory().Returns(temp.Path);
        _contentService.GetGameDirectory(Arg.Any<string>()).Returns(call => temp.Combine(call.Arg<string>()));
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([first, second]));
        _contentService.GetLocalGamesAsync().Returns([
            TestData.LocalGame(name: first.Nombre, id: first.Id),
            TestData.LocalGame(name: second.Nombre, id: second.Id)
        ]);
        var firstDownload = new TaskCompletionSource<DownloadResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        _downloadService.DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(firstDownload.Task, Task.FromResult(DownloadResult.Cancelled()));
        var library = CreateLibrary();
        await library.LibraryLoadedTask;

        using var vm = new GamesViewModel(_contentService, library, _globalViewModel, _manifestStore, _networkCostService, _messageDialog, _uiDispatcher, _mainWindowState, TimeSpan.Zero);
        vm.InstalledGames[0].IsUpdating.ShouldBeTrue();
        var uninstall = await vm.UninstallCoreAsync(second.Nombre);
        firstDownload.SetResult(DownloadResult.Cancelled());
        await vm.InitialLoadTask;

        uninstall.Outcome.ShouldBe(UninstallOutcome.Completed);
        vm.InstalledGames.Single().Nombre.ShouldBe(first.Nombre);
        await _downloadService.Received(1).DownloadAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateCommand_OnMeteredNetwork_StartsDownloadWithoutConfirmation()
    {
        InitEnglishStrings(autoUpdate: true);
        using var temp = new TempDirectoryFixture("manual-update-network-cost");
        _networkCostService.GetInternetConnectionCost().Returns(NetworkCost.Metered);
        ArrangeAvailableUpdate(temp.Path);
        var library = CreateLibrary();
        using var vm = new GamesViewModel(_contentService, library, _globalViewModel, _manifestStore, _networkCostService, _messageDialog, _uiDispatcher, _mainWindowState, TimeSpan.Zero);
        await vm.InitialLoadTask;
        await _downloadService.DidNotReceive().DownloadAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>());

        await vm.UpdateCommand.ExecuteAsync("Demo");

        _messageDialog.DidNotReceive().Confirm(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<MessageDialogIcon>(), Arg.Any<CancellationToken>());
        await _downloadService.Received(1).DownloadAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>());
    }

    private void ArrangeAvailableUpdate(string gamesRoot)
    {
        var id = Guid.NewGuid();
        _settingsService.GetGamesRootDirectory().Returns(gamesRoot);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Demo", version: "2.0.0", id: id)
        ]));
        _contentService.GetLocalGamesAsync().Returns([
            TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)
        ]);
        _downloadService.DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(DownloadResult.Cancelled());
    }

    [Fact]
    public async Task AutoUpdateOnStartup_WhenExecutableIsLocked_SkipsSilentlyWithoutDialogOrDownload()
    {
        InitEnglishStrings(autoUpdate: true);
        using var temp = new TempDirectoryFixture("autoupdate-locked");
        var id = Guid.NewGuid();
        var gameDir = temp.Combine("Demo");
        Directory.CreateDirectory(gameDir);
        var exePath = Path.Combine(gameDir, "Game.exe");
        File.WriteAllText(exePath, "binary");

        _settingsService.GetGamesRootDirectory().Returns(temp.Path);
        _contentService.GetGameDirectory("Demo").Returns(gameDir);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Demo", version: "2.0.0", id: id)
        ]));
        _contentService.GetLocalGamesAsync().Returns([
            TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)
        ]);

        var library = CreateLibrary();
        await library.LibraryLoadedTask;

        using var handle = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var vm = new GamesViewModel(_contentService, library, _globalViewModel, _manifestStore, _networkCostService, _messageDialog, _uiDispatcher, _mainWindowState, TimeSpan.Zero);
        await vm.InitialLoadTask;

        _messageDialog.ReceivedCalls().ShouldBeEmpty();
        vm.InstalledGames.Single().IsUpdating.ShouldBeFalse();
        await _downloadService.DidNotReceive().DownloadAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LibraryDownloadStatusChange_SynchronizesInstalledGameUpdatingState()
    {
        InitEnglishStrings();
        var id = Guid.NewGuid();
        var remote = TestData.Game(name: "Demo", version: "2.0.0", id: id);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([remote]));
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)]);

        var library = CreateLibrary();
        await library.LibraryLoadedTask;
        using var vm = new GamesViewModel(_contentService, library, _globalViewModel, _manifestStore, _networkCostService, _messageDialog, _uiDispatcher, _mainWindowState, TimeSpan.Zero);
        await vm.RefreshAsync();

        var installed = vm.InstalledGames.Single();
        installed.IsUpdating.ShouldBeFalse();
        installed.DownloadStatus.ShouldBe(GameDownloadStatus.UpdateAvailable);

        var libGame = library.Games.Single();
        libGame.DownloadStatus = GameDownloadStatus.Downloading;
        libGame.DownloadProgressValue = 42;
        libGame.DownloadSpeedBytesPerSec = 2_097_152;
        libGame.DownloadRemainingText = "· 1m 20s";

        installed.IsUpdating.ShouldBeTrue();
        installed.DownloadStatus.ShouldBe(GameDownloadStatus.Downloading);
        installed.DownloadProgressValue.ShouldBe(42);
        installed.DownloadSpeedText.ShouldBe(libGame.DownloadSpeedText);
        installed.DownloadRemainingText.ShouldBe("· 1m 20s");

        libGame.DownloadStatus = GameDownloadStatus.Extracting;
        libGame.DownloadProgressValue = 75;
        installed.IsUpdating.ShouldBeTrue();
        installed.DownloadStatus.ShouldBe(GameDownloadStatus.Extracting);
        installed.DownloadProgressValue.ShouldBe(75);

        libGame.DownloadStatus = GameDownloadStatus.Downloaded;
        installed.IsUpdating.ShouldBeFalse();
        installed.DownloadStatus.ShouldBe(GameDownloadStatus.Downloaded);

        vm.Dispose();
        libGame.DownloadStatus = GameDownloadStatus.Downloading;
        installed.DownloadStatus.ShouldBe(GameDownloadStatus.Downloaded);
    }

    [Fact]
    public async Task UpdateCommand_WhenPausedInLibrary_KeepsInstalledGameUpdatingAndProgressAfterLibraryRefresh()
    {
        InitEnglishStrings();
        using var temp = new TempDirectoryFixture("update-paused-sync");
        var id = Guid.NewGuid();
        var gameDir = temp.Combine("Demo");
        Directory.CreateDirectory(gameDir);

        _settingsService.GetGamesRootDirectory().Returns(temp.Path);
        _contentService.GetGameDirectory("Demo").Returns(gameDir);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(
            CatalogueResult.Loaded([TestData.Game(name: "Demo", version: "2.0.0", id: id)]),
            CatalogueResult.Loaded([TestData.Game(name: "Demo", version: "2.0.0", id: id)]));
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)]);
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                ci.ArgAt<IProgress<DownloadProgressInfo>>(2).Report(new DownloadProgressInfo(35, 350, 1000, 1024));
                return Task.FromResult(DownloadResult.Cancelled());
            });

        var library = CreateLibrary();
        await library.LibraryLoadedTask;
        using var vm = new GamesViewModel(_contentService, library, _globalViewModel, _manifestStore, _networkCostService, _messageDialog, _uiDispatcher, _mainWindowState, TimeSpan.Zero);
        await vm.RefreshAsync();

        await vm.UpdateCommand.ExecuteAsync("Demo");

        var installed = vm.InstalledGames.Single();
        installed.IsUpdating.ShouldBeTrue();
        installed.DownloadStatus.ShouldBe(GameDownloadStatus.Paused);

        await library.RefreshAsync();

        installed.IsUpdating.ShouldBeTrue();
        installed.DownloadStatus.ShouldBe(GameDownloadStatus.Paused);
        library.Games.Single().DownloadProgressValue = 60;
        installed.DownloadProgressValue.ShouldBe(60);
    }

    private async Task<(GamesViewModel Vm, string GameDir, string ManifestPath, List<string> Launched)> InstallGameWithRealServicesAsync(TempDirectoryFixture temp, Process? process = null)
    {
        var archive = TestData.Zip(("Game.exe", "game-binary"), ("mkxp.json", "{}"));
        var gamesRoot = temp.Combine("games");
        _settingsService.GetGamesRootDirectory().Returns(gamesRoot);
        var manifestStore = new FileInstalledGameManifestStore(new InstalledGameManifestOptions(temp.Combine("manifests")), _settingsService);
        var httpFactory = new HttpClientFactoryStub();
        httpFactory.HandlerFor("Content").RespondWithJson("list.json",
            $$"""[{"id":"{{Guid.NewGuid()}}","nombre":"Demo","version":"1.0.0","sha256":"{{Convert.ToHexString(SHA256.HashData(archive))}}"}]""");
        var contentService = new ContentService(
            httpFactory,
            new ContentOptions("https://content.test/list.json", "https://content.test/notifications.json", "https://content.test/flag.txt"),
            _settingsService,
            manifestStore);
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(async ci =>
            {
                var zipPath = ci.ArgAt<string>(1);
                Directory.CreateDirectory(Path.GetDirectoryName(zipPath)!);
                await File.WriteAllBytesAsync(zipPath, archive);
                return DownloadResult.Succeeded();
            });
        var library = new LibraryViewModel(contentService, _settingsService, _downloadService, _globalViewModel, _downloadOptions,
            _downloadLocationService, Substitute.For<IDownloadLocationNotifier>(), manifestStore, _messageDialog, _libraryDialogs);
        await library.LibraryLoadedTask;
        var game = library.Games.Single();
        await library.StartSessionAsync(game, new GameDownloadArgs(game.GameId, game.Version, game.RutaRelativa), "https://download.test/demo.zip", specialConfig: null, isUpdate: false);

        var launched = new List<string>();
        var vm = new GamesViewModel(contentService, library, _globalViewModel, manifestStore, _networkCostService, _messageDialog, _uiDispatcher, _mainWindowState, TimeSpan.Zero,
            path => { launched.Add(path); return process; });
        await vm.RefreshAsync();
        return (vm, Path.Combine(gamesRoot, "Demo"), Path.Combine(manifestStore.GetBucketDirectory(), "demo.json"), launched);
    }

    [Fact]
    public async Task PlayCommand_WhenGameRewroteMkxpJson_LaunchesExecutable()
    {
        InitEnglishStrings();
        using var temp = new TempDirectoryFixture("play-modified");
        var (vm, gameDir, manifestPath, launched) = await InstallGameWithRealServicesAsync(temp);
        File.Exists(manifestPath).ShouldBeTrue();
        File.WriteAllText(Path.Combine(gameDir, "mkxp.json"), """{"fullscreen":true}""");

        vm.PlayCommand.Execute("Demo");

        launched.ShouldBe([Path.Combine(gameDir, "Game.exe")]);
        _messageDialog.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData("""{"mkxp.json":{"size":2,"sha256":"44136fa355b3678a1146ad16f7e8649e94fb4fc21fe77e8310c060f61caaff8a","lastModifiedUtcTicks":1}}""")]
    [InlineData("""{"../evil.exe":{"size":-1,"sha256":"bad-hash"}}""")]
    public async Task PlayCommand_WhenManifestHasFilesField_LaunchesExecutableAndKeepsManifestMetadata(string files)
    {
        InitEnglishStrings();
        using var temp = new TempDirectoryFixture("play-files-field");
        var (vm, gameDir, manifestPath, launched) = await InstallGameWithRealServicesAsync(temp);
        File.WriteAllText(manifestPath, $$"""{"gameId":"demo","id":"{{vm.InstalledGames.Single().Id}}","name":"Demo","version":"0.9.0","tipo":"Beta","files":{{files}}}""");
        File.WriteAllText(Path.Combine(gameDir, "mkxp.json"), """{"fullscreen":true}""");
        await vm.RefreshAsync();

        vm.PlayCommand.Execute("Demo");

        launched.ShouldBe([Path.Combine(gameDir, "Game.exe")]);
        var installed = vm.InstalledGames.Single();
        installed.InstalledVersion.ShouldBe("0.9.0");
        installed.Tipo.ShouldBe("Beta");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PlayCommand_WhenManifestIsMissingOrUnreadable_LaunchesExecutable(bool isMissing)
    {
        InitEnglishStrings();
        using var temp = new TempDirectoryFixture("play-no-manifest");
        var (vm, gameDir, manifestPath, launched) = await InstallGameWithRealServicesAsync(temp);
        if (isMissing) File.Delete(manifestPath);
        else File.WriteAllText(manifestPath, "{corrupt");
        await vm.RefreshAsync();

        vm.PlayCommand.Execute("Demo");

        launched.ShouldBe([Path.Combine(gameDir, "Game.exe")]);
        vm.InstalledGames.Single().InstalledVersion.ShouldBe("1.0.0");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PlayCommand_WhenGameFolderOrExecutableIsMissing_ShowsErrorWithoutLaunching(bool isFolderMissing)
    {
        var settings = InitEnglishStrings();
        using var temp = new TempDirectoryFixture("play-not-found");
        var (vm, gameDir, _, launched) = await InstallGameWithRealServicesAsync(temp);
        if (isFolderMissing) Directory.Delete(gameDir, recursive: true);
        else File.Delete(Path.Combine(gameDir, "Game.exe"));

        vm.PlayCommand.Execute("Demo");

        launched.ShouldBeEmpty();
        _messageDialog.ReceivedCalls().ShouldHaveSingleItem();
        _messageDialog.Received(1).Show(settings.Strings.GameExeNotFoundTitle, settings.Strings.GameExeNotFoundMessage, MessageDialogIcon.Error);
    }

    [Fact]
    public async Task UninstallCoreAsync_WhenCompleted_RemovesManifest()
    {
        using var temp = new TempDirectoryFixture("uninstall-removes-manifest");
        var (vm, _) = await CreateSutWithInstalledGameAsync(temp);

        var result = await vm.UninstallCoreAsync("Demo");

        result.Outcome.ShouldBe(UninstallOutcome.Completed);
        await _manifestStore.Received(1).RemoveAsync("demo", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UninstallCoreAsync_WhenRegistryRemovalFails_DoesNotRemoveManifest()
    {
        using var temp = new TempDirectoryFixture("uninstall-keeps-manifest-on-reg-fail");
        var (vm, _) = await CreateSutWithInstalledGameAsync(temp);
        _contentService.RemoveGameRegistryAsync("Demo")
            .Returns<Task>(_ => throw new IOException("Registry locked"));

        var result = await vm.UninstallCoreAsync("Demo");

        result.Outcome.ShouldBe(UninstallOutcome.RegistryUpdateFailed);
        await _manifestStore.DidNotReceive().RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UninstallCommand_WhenOneItemIsLeft_NamesIt()
    {
        var strings = InitEnglishStrings().Strings;
        using var temp = new TempDirectoryFixture("uninstall-one-left");
        var (vm, gameDir) = await CreateSutWithInstalledGameAsync(temp);
        var locked = Path.Combine(gameDir, "Data", "save.dat");
        _messageDialog.Confirm(strings.UninstallConfirmTitle, Arg.Any<string>(), Arg.Any<MessageDialogIcon>()).Returns(true);
        using var handle = new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.None);

        await vm.UninstallCommand.ExecuteAsync("Demo");

        _messageDialog.Received(1).Confirm(strings.UninstallErrorTitle, string.Format(strings.UninstallErrorMessage, "Demo", locked), MessageDialogIcon.Error);
        Directory.EnumerateFiles(gameDir, "*", SearchOption.AllDirectories).ShouldBe([locked]);
    }

    [Fact]
    public async Task UninstallCommand_WhenSeveralItemsAreLeft_CountsThemAndNamesTheGameFolder()
    {
        var strings = InitEnglishStrings().Strings;
        using var temp = new TempDirectoryFixture("uninstall-several-left");
        var (vm, gameDir) = await CreateSutWithInstalledGameAsync(temp);
        _messageDialog.Confirm(strings.UninstallConfirmTitle, Arg.Any<string>(), Arg.Any<MessageDialogIcon>()).Returns(true);
        using var first = new FileStream(Path.Combine(gameDir, "Data", "save.dat"), FileMode.Open, FileAccess.Read, FileShare.None);
        using var second = new FileStream(Path.Combine(gameDir, "Data", "other.dat"), FileMode.Create, FileAccess.Write, FileShare.None);

        await vm.UninstallCommand.ExecuteAsync("Demo");

        var message = string.Format(strings.UninstallErrorSeveralMessage, "Demo", gameDir, 2);
        _messageDialog.Received(1).Confirm(strings.UninstallErrorTitle, message, MessageDialogIcon.Error);
        await _contentService.Received(1).RemoveGameRegistryAsync("Demo");
    }

    [Fact]
    public async Task UninstallCoreAsync_WhenTheGamesRootDisappears_KeepsTheGameAndItsManifest()
    {
        using var temp = new TempDirectoryFixture("uninstall-missing-root");
        var (vm, _, manifestPath, _) = await InstallGameWithRealServicesAsync(temp);
        Directory.Delete(temp.Combine("games"), recursive: true);

        var result = await vm.UninstallCoreAsync("Demo");

        result.Outcome.ShouldBe(UninstallOutcome.RegistryUpdateFailed);
        vm.InstalledGames.ShouldHaveSingleItem().IsUninstalling.ShouldBeFalse();
        File.Exists(manifestPath).ShouldBeTrue();
    }

    [Fact]
    public async Task UninstallCommand_UntilTheGameIsUnregistered_BlocksChangingTheDownloadDirectory()
    {
        var settings = TestData.SettingsViewModel(global: _globalViewModel);
        var notifications = 0;
        settings.BrowseDownloadDirectoryCommand.CanExecuteChanged += (_, _) => notifications++;
        _messageDialog.Confirm(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<MessageDialogIcon>()).Returns(true);
        using var temp = new TempDirectoryFixture("uninstall-blocks-directory");
        var (vm, _) = await CreateSutWithInstalledGameAsync(temp);
        var allowedWhileUnregistering = true;
        _contentService.RemoveGameRegistryAsync("Demo").Returns(_ =>
        {
            allowedWhileUnregistering = settings.BrowseDownloadDirectoryCommand.CanExecute(null);
            return Task.CompletedTask;
        });

        await vm.UninstallCommand.ExecuteAsync("Demo");

        allowedWhileUnregistering.ShouldBeFalse();
        settings.BrowseDownloadDirectoryCommand.CanExecute(null).ShouldBeTrue();
        notifications.ShouldBe(2);
    }

    [Fact]
    public async Task Constructor_WhileTheCatalogueIsPending_ShowsTheInstalledGamesAndLetsThemStart()
    {
        InitEnglishStrings();
        var gameDir = _gamesRoot.Combine("Demo");
        Directory.CreateDirectory(gameDir);
        File.WriteAllText(Path.Combine(gameDir, "Game.exe"), "binary");
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo")]);
        var catalogue = PendingCatalogue();
        var launched = new List<string>();

        using var vm = CreateSut(CreateLibrary(), path => { launched.Add(path); return null; });
        vm.PlayCommand.Execute("Demo");

        (vm.IsLoading, vm.IsEmpty, vm.IsListVisible).ShouldBe((false, false, true));
        vm.InstalledGames.Single().IsInCatalogue.ShouldBeFalse();
        launched.ShouldBe([Path.Combine(gameDir, "Game.exe")]);
        catalogue.SetResult(CatalogueResult.Failed());
        await vm.InitialLoadTask;
    }

    [Fact]
    public async Task CatalogueArrival_UpdatesTheSameCardsWithoutReloadingTheList()
    {
        InitEnglishStrings();
        var first = TestData.Game(name: "First", version: "2.0.0", logo: "/logos/first.png");
        var second = TestData.Game(name: "Second", version: "1.0.0");
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "First", id: first.Id), TestData.LocalGame(name: "Second", id: second.Id), TestData.LocalGame(name: "Third")]);
        var catalogue = PendingCatalogue();
        var library = CreateLibrary();
        using var vm = CreateSut(library);
        var cards = vm.InstalledGames.ToList();
        cards[1].IsUninstalling = true;
        using var recorder = new PropertyChangedRecorder(vm);

        catalogue.SetResult(CatalogueResult.Loaded([second, first]));
        await vm.InitialLoadTask;

        vm.InstalledGames.ShouldBe(cards);
        recorder.Changes.ShouldBeEmpty();
        cards.Select(card => (card.HasUpdate, card.UpdateVersion, card.Logo, card.CanSwitchSpecialVersion))
            .ShouldBe([(true, "2.0.0", "/logos/first.png", true), (false, "", "", false), (false, "", "", false)]);
        cards[1].IsUninstalling.ShouldBeTrue();
        library.Games.Single(game => game.Nombre == "First").DownloadStatus = GameDownloadStatus.Extracting;
        (cards[0].DownloadStatus, cards[0].IsUpdating).ShouldBe((GameDownloadStatus.Extracting, true));
    }

    [Theory]
    [InlineData(CatalogueOutcome.Failed)]
    [InlineData(CatalogueOutcome.Blocked)]
    public async Task CatalogueArrival_WhenItIsNotAvailable_KeepsTheInstalledGames(CatalogueOutcome outcome)
    {
        InitEnglishStrings(autoUpdate: true);
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo")]);
        var catalogue = PendingCatalogue();
        using var vm = CreateSut(CreateLibrary());
        var card = vm.InstalledGames.Single();

        catalogue.SetResult(outcome == CatalogueOutcome.Failed ? CatalogueResult.Failed() : CatalogueResult.Blocked());
        await vm.InitialLoadTask;

        vm.InstalledGames.ShouldBe([card]);
        (vm.IsLoading, card.HasUpdate, card.CanSwitchSpecialVersion).ShouldBe((false, false, false));
    }

    [Fact]
    public async Task IsEmpty_UntilTheInstalledGamesAreRead_IsFalse()
    {
        var localGames = new TaskCompletionSource<List<LocalGameInfo>>();
        var library = CreateLibrary();
        _contentService.GetLocalGamesAsync().Returns(localGames.Task);
        using var vm = CreateSut(library);

        var whileReading = (vm.IsLoading, vm.IsEmpty);
        localGames.SetResult([]);
        await vm.InitialLoadTask;

        whileReading.ShouldBe((true, false));
        (vm.IsLoading, vm.IsEmpty).ShouldBe((false, true));
    }

    [Fact]
    public async Task RefreshAsync_WhileAnotherLoadIsRunning_ShowsTheLastRead()
    {
        var library = CreateLibrary();
        var older = new TaskCompletionSource<List<LocalGameInfo>>();
        var newer = Task.FromResult<List<LocalGameInfo>>([TestData.LocalGame(name: "New")]);
        _contentService.GetLocalGamesAsync().Returns(older.Task, newer);
        using var vm = CreateSut(library);

        var refresh = vm.RefreshAsync();
        older.SetResult([TestData.LocalGame(name: "Old")]);
        await Task.WhenAll(vm.InitialLoadTask, refresh);

        vm.InstalledGames.Single().Nombre.ShouldBe("New");
        vm.IsLoading.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshAsync_WithoutChanges_KeepsTheSameCardsAndUpdatesTheirPlaytime()
    {
        var game = TestData.LocalGame(name: "Demo", id: Guid.NewGuid());
        _contentService.GetLocalGamesAsync().Returns([game]);
        var vm = await CreateSutAsync();
        var card = vm.InstalledGames.Single();
        _contentService.GetAllPlaytimesAsync().Returns(new Dictionary<Guid, int> { [game.Id] = 7 });
        using var recorder = new PropertyChangedRecorder(vm);

        await vm.RefreshAsync();

        vm.InstalledGames.ShouldBe([card]);
        card.PlaytimeMinutes.ShouldBe(7);
        recorder.Changes.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("2.0.0", null)]
    [InlineData("1.0.0", "Beta")]
    public async Task RefreshAsync_WhenTheInstalledVersionChanged_ReplacesTheCard(string version, string? tipo)
    {
        var id = Guid.NewGuid();
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)]);
        var vm = await CreateSutAsync();
        _contentService.GetLocalGamesAsync().Returns([new LocalGameInfo { Id = id, Nombre = "Demo", Version = version, Tipo = tipo }]);

        await vm.RefreshAsync();

        var card = vm.InstalledGames.Single();
        (card.InstalledVersion, card.Tipo).ShouldBe((version, tipo));
    }

    [Fact]
    public async Task GameInstalled_WhileTheInstalledGamesAreRead_KeepsTheNewGame()
    {
        var library = CreateLibrary();
        using var vm = CreateSut(library);
        await vm.InitialLoadTask;
        var before = new TaskCompletionSource<List<LocalGameInfo>>();
        _contentService.GetLocalGamesAsync().Returns(before.Task, Task.FromResult<List<LocalGameInfo>>([TestData.LocalGame(name: "Demo")]));

        var refresh = vm.RefreshAsync();
        GetGameInstalledHandler(library).ShouldNotBeNull().Invoke("Demo", "1.0.0", null);
        before.SetResult([]);
        await refresh;

        vm.InstalledGames.Single().Nombre.ShouldBe("Demo");
        vm.IsListVisible.ShouldBeTrue();
    }

    [Fact]
    public async Task GameInstalled_WithAnEmptyList_AnnouncesThatItIsNoLongerEmpty()
    {
        var library = CreateLibrary();
        using var vm = CreateSut(library);
        await vm.InitialLoadTask;
        using var recorder = new PropertyChangedRecorder(vm);

        GetGameInstalledHandler(library).ShouldNotBeNull().Invoke("Demo", "1.0.0", null);

        (vm.IsEmpty, vm.IsListVisible).ShouldBe((false, true));
        recorder.Changes.ShouldBe([nameof(vm.IsEmpty), nameof(vm.IsListVisible)]);
    }

    [Fact]
    public async Task UninstallCoreAsync_WhileTheInstalledGamesAreRead_DoesNotBringTheGameBack()
    {
        var game = TestData.LocalGame(name: "Demo");
        _contentService.GetLocalGamesAsync().Returns([game]);
        var vm = await CreateSutAsync();
        var before = new TaskCompletionSource<List<LocalGameInfo>>();
        _contentService.GetLocalGamesAsync().Returns(before.Task, Task.FromResult<List<LocalGameInfo>>([]));

        var refresh = vm.RefreshAsync();
        await vm.UninstallCoreAsync("Demo");
        before.SetResult([game]);
        await refresh;

        vm.InstalledGames.ShouldBeEmpty();
    }

    [Fact]
    public async Task RefreshAsync_DuringAnUninstall_KeepsItsCardUntilItEnds()
    {
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", id: Guid.NewGuid())]);
        var unregistered = new TaskCompletionSource();
        _contentService.RemoveGameRegistryAsync("Demo").Returns(unregistered.Task);
        var vm = await CreateSutAsync();
        var card = vm.InstalledGames.Single();

        var uninstall = vm.UninstallCoreAsync("Demo");
        await vm.RefreshAsync();
        var during = (vm.InstalledGames.Single() == card, card.IsUninstalling);
        unregistered.SetResult();
        await uninstall;

        during.ShouldBe((true, true));
        vm.InstalledGames.ShouldBeEmpty();
    }

    [Fact]
    public async Task AutoUpdateOnStartup_WhenTheGameIsBeingUninstalled_SkipsItsDownload()
    {
        InitEnglishStrings(autoUpdate: true);
        using var temp = new TempDirectoryFixture("autoupdate-uninstalling");
        ArrangeAvailableUpdate(temp.Path);
        var game = TestData.Game(name: "Demo", version: "2.0.0", id: (await _contentService.GetLocalGamesAsync()).Single().Id);
        var catalogue = PendingCatalogue();
        var unregistered = new TaskCompletionSource();
        _contentService.RemoveGameRegistryAsync("Demo").Returns(unregistered.Task);
        using var vm = CreateSut(CreateLibrary());

        var uninstall = vm.UninstallCoreAsync("Demo");
        catalogue.SetResult(CatalogueResult.Loaded([game]));
        await vm.InitialLoadTask;
        unregistered.SetResult();
        await uninstall;

        vm.InstalledGames.ShouldBeEmpty();
        await _downloadService.DidNotReceiveWithAnyArgs().DownloadAsync(default!, default!, default!, default);
    }

    private TaskCompletionSource<CatalogueResult> PendingCatalogue()
    {
        var catalogue = new TaskCompletionSource<CatalogueResult>();
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(catalogue.Task);
        return catalogue;
    }

    private GamesViewModel CreateSut(LibraryViewModel library, Func<string, Process?>? launchProcess = null) =>
        new(_contentService, library, _globalViewModel, _manifestStore, _networkCostService, _messageDialog, _uiDispatcher, _mainWindowState, TimeSpan.Zero, launchProcess);
}
