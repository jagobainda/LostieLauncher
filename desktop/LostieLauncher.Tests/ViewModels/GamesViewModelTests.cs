using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.ViewModels;
using System.Diagnostics;
using System.Reflection;

namespace LostieLauncher.Tests.ViewModels;

[Collection(WpfCollection.Name)]
public class GamesViewModelTests
{
    private readonly IContentService _contentService = Substitute.For<IContentService>();
    private readonly ISettingsService _settingsService = Substitute.For<ISettingsService>();
    private readonly IDownloadService _downloadService = Substitute.For<IDownloadService>();
    private readonly DownloadOptions _downloadOptions = new(BaseUrl: "https://download.test");
    private readonly GlobalViewModel _globalViewModel = new();

    public GamesViewModelTests(WpfApplicationFixture _)
    {
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([]));
        _contentService.GetLocalGamesAsync().Returns([]);
        _contentService.GetAllPlaytimesAsync().Returns(new Dictionary<Guid, int>());
        _contentService.GetGameDirectory(Arg.Any<string>()).Returns(ci => Path.Combine(Path.GetTempPath(), "LostieLauncherTests-nonexistent", ci.Arg<string>()!));
    }

    private LibraryViewModel CreateLibrary(Action<string, string>? showMessageDialog = null) => new(_contentService, _settingsService, _downloadService, _globalViewModel, _downloadOptions,
        Substitute.For<IDownloadLocationService>(), Substitute.For<IDownloadLocationNotifier>(), showMessageDialog);

    private async Task<GamesViewModel> CreateSutAsync(TimeSpan? uninstallDeparture = null)
    {
        var library = CreateLibrary();
        await library.LibraryLoadedTask;
        var sut = new GamesViewModel(_contentService, library, _globalViewModel, uninstallDeparture ?? TimeSpan.Zero);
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
        var gameDir = Path.Combine(Path.GetTempPath(), "LostieLauncherTests-" + Guid.NewGuid());
        Directory.CreateDirectory(Path.Combine(gameDir, "ayuda"));
        try
        {
            _contentService.GetGameDirectory("Demo").Returns(gameDir);
            var vm = await CreateSutAsync();
            var local = TestData.LocalGame(name: "Demo", version: "1.0.0", id: id);
            var playtimes = new Dictionary<Guid, int> { [id] = 42 };

            var info = vm.BuildInstalledGameInfo(local, playtimes);

            info.PlaytimeMinutes.ShouldBe(42);
            info.HasHelpFolder.ShouldBeTrue();
            info.Nombre.ShouldBe("Demo");
            info.InstalledVersion.ShouldBe("1.0.0");
        }
        finally
        {
            if (Directory.Exists(gameDir)) Directory.Delete(gameDir, recursive: true);
        }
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
        var sut = new GamesViewModel(_contentService, library, _globalViewModel);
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
        var tempRoot = Path.Combine(Path.GetTempPath(), "LostieLauncherTests-DeletedGame-" + Guid.NewGuid());
        _contentService.GetGameDirectory("DeletedGame").Returns(tempRoot);
        var vm = await CreateSutAsync();

        Directory.Exists(tempRoot).ShouldBeFalse();

        vm.OpenHelpFolderCommand.Execute("DeletedGame");

        _contentService.Received(1).GetGameDirectory("DeletedGame");
    }

    [Fact]
    public async Task OpenHelpFolder_WithValidDirectoryButNoHelpSubfolder_DoesNotThrow()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "LostieLauncherTests-" + Guid.NewGuid());
        Directory.CreateDirectory(tempRoot);
        try
        {
            _contentService.GetGameDirectory("NoHelp").Returns(tempRoot);
            var vm = await CreateSutAsync();

            var act = () => vm.OpenHelpFolderCommand.Execute("NoHelp");

            Should.NotThrow(act);
        }
        finally
        {
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    public async Task Dispose_WhenCalledTwice_DoesNotThrow()
    {
        var sut = await CreateSutAsync();

        sut.Dispose();
        var act = sut.Dispose;

        Should.NotThrow(act);
    }

    private static int GetGameInstalledSubscriberCount(LibraryViewModel library)
    {
        var field = typeof(LibraryViewModel).GetField("GameInstalled", BindingFlags.Instance | BindingFlags.NonPublic);
        var subscribers = field?.GetValue(library) as Delegate;
        return subscribers?.GetInvocationList().Length ?? 0;
    }

    [Fact]
    public async Task TrackPlaySession_WhileTheGameIsRunning_MarksItAsRunning()
    {
        var vm = await CreateSutAsync();
        using var process = StartBlockingProcess();

        try
        {
            vm.TrackPlaySession(process, "Demo", Guid.Empty, DateTime.UtcNow);

            _globalViewModel.ActivePlaySessions.ShouldBe(1);
            _globalViewModel.IsGameRunning.ShouldBeTrue();
        }
        finally
        {
            process.Kill(entireProcessTree: true);
        }
    }

    [Fact]
    public async Task TrackPlaySession_WhenTheGameProcessExits_ClosesTheSession()
    {
        var vm = await CreateSutAsync();
        using var process = StartBlockingProcess();
        vm.TrackPlaySession(process, "Demo", Guid.Empty, DateTime.UtcNow);
        _globalViewModel.IsGameRunning.ShouldBeTrue();

        process.Kill(entireProcessTree: true);

        await WaitUntilAsync(() => !_globalViewModel.IsGameRunning);
        _globalViewModel.ActivePlaySessions.ShouldBe(0);
    }

    [Fact]
    public async Task TrackPlaySession_WhenTheProcessHasAlreadyExited_DoesNotLeaveTheSessionOpen()
    {
        var vm = await CreateSutAsync();
        using var process = StartBlockingProcess();
        process.Kill(entireProcessTree: true);
        await process.WaitForExitAsync();

        vm.TrackPlaySession(process, "Demo", Guid.Empty, DateTime.UtcNow);

        await WaitUntilAsync(() => !_globalViewModel.IsGameRunning);
        _globalViewModel.ActivePlaySessions.ShouldBe(0);
    }

    private static Process StartBlockingProcess() => Process.Start(new ProcessStartInfo("cmd.exe", "/c pause")
    {
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardInput = true,
        RedirectStandardOutput = true
    })!;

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
        using var process = StartBlockingProcess();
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
            process.Kill(entireProcessTree: true);
        }
    }

    [Fact]
    public async Task UninstallCoreAsync_AfterTheGameHasExited_UninstallsNormally()
    {
        using var temp = new TempDirectoryFixture("uninstall-after-exit");
        var (vm, gameDir) = await CreateSutWithInstalledGameAsync(temp);
        using var process = StartBlockingProcess();
        vm.TrackPlaySession(process, "Demo", Guid.Empty, DateTime.UtcNow);
        process.Kill(entireProcessTree: true);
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
    [InlineData(typeof(System.Text.Json.JsonException))]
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

        var vm = new GamesViewModel(_contentService, library, _globalViewModel, TimeSpan.Zero);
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
        var vm = new GamesViewModel(_contentService, library, _globalViewModel, TimeSpan.Zero);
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
        var settingsService = Substitute.For<ISettingsService>();
        settingsService.Load().Returns(new AppSettings { Language = AppLanguage.Eng });
        var settings = new SettingsViewModel(
            settingsService,
            Substitute.For<IWindowsStartupService>(),
            new GlobalViewModel(),
            Substitute.For<IUpdateService>(),
            Substitute.For<IDownloadLocationService>(),
            Substitute.For<IDownloadLocationNotifier>());

        var id = Guid.NewGuid();
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Demo", version: "1.0.0", id: id)
        ]));
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)]);

        var dialogs = new List<(string Title, string Message)>();
        var library = CreateLibrary((t, m) => dialogs.Add((t, m)));
        await library.LibraryLoadedTask;

        var vm = new GamesViewModel(_contentService, library, _globalViewModel, TimeSpan.Zero);
        await vm.RefreshAsync();

        var navigated = false;
        vm.NavigateToLibraryRequested += () => navigated = true;
        _globalViewModel.IsDownloading = true;

        await vm.SwitchToSpecialVersionCommand.ExecuteAsync("Demo");

        navigated.ShouldBeTrue();
        dialogs.ShouldHaveSingleItem();
        dialogs[0].Title.ShouldBe(settings.Strings.UpdateCheckBusyTitle);
        dialogs[0].Message.ShouldBe(settings.Strings.SpecialVersionBusyMessage);
    }
}
