using LostieLauncher.Content;
using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.Utils;
using LostieLauncher.ViewModels;
using System.Security.Cryptography;
using System.Text.Json;

namespace LostieLauncher.Tests.ViewModels;

[Collection(AvaloniaCollection.Name)]
public class LibraryViewModelTests
{
    private readonly IContentService _contentService = Substitute.For<IContentService>();
    private readonly ISettingsService _settingsService = Substitute.For<ISettingsService>();
    private readonly IDownloadService _downloadService = Substitute.For<IDownloadService>();
    private readonly DownloadOptions _downloadOptions = new(BaseUrl: "https://download.test");
    private readonly GlobalViewModel _globalViewModel = new(new SynchronousUiDispatcher());
    private readonly IDownloadLocationService _downloadLocation = Substitute.For<IDownloadLocationService>();
    private readonly IDownloadLocationNotifier _downloadLocationNotifier = Substitute.For<IDownloadLocationNotifier>();
    private readonly IMessageDialog _messageDialog = Substitute.For<IMessageDialog>();
    private readonly ILibraryDialogs _libraryDialogs = Substitute.For<ILibraryDialogs>();
    private readonly IInstalledGameManifestStore _manifestStore = Substitute.For<IInstalledGameManifestStore>();

    public LibraryViewModelTests(AvaloniaApplicationFixture _)
    {
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([]));
        _contentService.GetLocalGamesAsync().Returns([]);
        _contentService.GetAllPlaytimesAsync().Returns(new Dictionary<Guid, int>());

        _downloadLocation.Probe(Arg.Any<string>())
            .Returns(ci => DirectoryProbeResult.Usable(ci.Arg<string>()));
    }

    private LibraryViewModel CreateSut(DownloadOptions? downloadOptions = null) => new(
        _contentService, _settingsService,
        _downloadService, _globalViewModel, downloadOptions ?? _downloadOptions,
        _downloadLocation, _downloadLocationNotifier, _manifestStore, _messageDialog, _libraryDialogs);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StartDownloadCommand_WhenConfirmationCloses_OnlyLooksUpKeyIfConfirmed(bool confirm)
    {
        const string key = "TEST-1234-ABCD-5678-WXYZ";
        using var root = new TempDirectoryFixture("download-key-dialog");
        var downloadPath = root.Combine("Alpha");
        var strings = InitEnglishStrings();
        var game = TestData.Game(name: "Alpha", version: "1.0.0");
        var args = new GameDownloadArgs(game.GameId, game.Version, game.RutaRelativa);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([game]));
        _contentService.GetGameDirectory(game.Nombre).Returns(downloadPath);
        _libraryDialogs.ConfirmDownload(game, args, downloadPath, strings).Returns(confirm ? args with { Key = key } : null);
        _downloadService.FetchSpecialVersionConfigAsync(key, Arg.Any<CancellationToken>()).Returns(SpecialVersionConfigResult.NotFound());
        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        await vm.StartDownloadCommand.ExecuteAsync(args);

        _libraryDialogs.ReceivedCalls().ShouldHaveSingleItem();
        _libraryDialogs.Received(1).ConfirmDownload(game, args, downloadPath, strings);
        await AssertKeyLookupAsync(confirm, key, strings);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SwitchToSpecialVersionAsync_WhenPromptCloses_OnlyLooksUpKeyIfConfirmed(bool confirm)
    {
        const string key = "TEST-1234-ABCD-5678-WXYZ";
        using var root = new TempDirectoryFixture("switch-key-dialog");
        var strings = InitEnglishStrings();
        var game = TestData.Game(name: "Alpha", version: "1.0.0");
        var args = new GameDownloadArgs(game.GameId, game.Version, game.RutaRelativa);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([game]));
        _contentService.GetGameDirectory(game.Nombre).Returns(root.Combine("Alpha"));
        _libraryDialogs.PromptSpecialVersionKey(strings).Returns(confirm ? key : null);
        _downloadService.FetchSpecialVersionConfigAsync(key, Arg.Any<CancellationToken>()).Returns(SpecialVersionConfigResult.NotFound());
        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        await vm.SwitchToSpecialVersionAsync(args, CancellationToken.None, confirmExecutableLock: true);

        _libraryDialogs.ReceivedCalls().ShouldHaveSingleItem();
        _libraryDialogs.Received(1).PromptSpecialVersionKey(strings);
        await AssertKeyLookupAsync(confirm, key, strings);
    }

    private async Task AssertKeyLookupAsync(bool confirmed, string key, IStrings strings)
    {
        if (confirmed)
        {
            await _downloadService.Received(1).FetchSpecialVersionConfigAsync(key, Arg.Any<CancellationToken>());
            _messageDialog.ReceivedCalls().ShouldHaveSingleItem();
            _messageDialog.Received(1).Show(strings.DownloadKeyNotFoundTitle, strings.DownloadKeyNotFoundMessage, MessageDialogIcon.Error);
            return;
        }

        await _downloadService.DidNotReceive().FetchSpecialVersionConfigAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        _messageDialog.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(GameDownloadStatus.Downloading, false)]
    [InlineData(GameDownloadStatus.Paused, false)]
    [InlineData(GameDownloadStatus.VerifyingIntegrity, false)]
    [InlineData(GameDownloadStatus.Extracting, false)]
    [InlineData(GameDownloadStatus.Downloaded, true)]
    [InlineData(GameDownloadStatus.Available, true)]
    [InlineData(GameDownloadStatus.UpdateAvailable, true)]
    public void ConfirmDownloadCancellation_PhaseChanges_DismissesOnlyOnceTheSessionCanNoLongerBeCancelled(GameDownloadStatus status, bool dismissed)
    {
        var game = new GameInfo { DownloadStatus = GameDownloadStatus.Downloading };

        var confirmed = LibraryViewModel.ConfirmDownloadCancellation(game, token =>
        {
            game.DownloadStatus = status;
            token.IsCancellationRequested.ShouldBe(dismissed);
            return true;
        });

        confirmed.ShouldBe(!dismissed);
        game.DownloadStatus = GameDownloadStatus.Downloading;
        game.DownloadStatus = GameDownloadStatus.Extracting;
    }

    [Fact]
    public void ConfirmDownloadCancellation_AlreadyInstalled_DoesNotOpenDialog()
    {
        var game = new GameInfo { DownloadStatus = GameDownloadStatus.Downloaded };

        var confirmed = LibraryViewModel.ConfirmDownloadCancellation(game, _ => throw new InvalidOperationException());

        confirmed.ShouldBeFalse();
    }

    [Theory]
    [InlineData(GameDownloadStatus.VerifyingIntegrity)]
    [InlineData(GameDownloadStatus.Extracting)]
    public void ConfirmDownloadCancellation_WhileInstalling_OpensDialogAndConfirms(GameDownloadStatus status)
    {
        var game = new GameInfo { DownloadStatus = status };

        var confirmed = LibraryViewModel.ConfirmDownloadCancellation(game, _ => true);

        confirmed.ShouldBeTrue();
    }

    [Fact]
    public void ConfirmDownloadCancellation_UserDeclines_DoesNotConfirm()
    {
        var game = new GameInfo { DownloadStatus = GameDownloadStatus.Paused };

        var confirmed = LibraryViewModel.ConfirmDownloadCancellation(game, _ => false);

        confirmed.ShouldBeFalse();
        game.DownloadStatus = GameDownloadStatus.Extracting;
    }

    [Fact]
    public async Task Constructor_TriggersInitialLoad_ResolvingLibraryLoadedTask()
    {
        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        vm.IsLoading.ShouldBeFalse();
    }

    [Fact]
    public async Task LoadGames_WhenRemoteHasGameAndLocalIsOlder_FlagsItAsUpdateAvailable()
    {
        var id = Guid.NewGuid();
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Demo", version: "2.0.0", id: id)
        ]));
        _contentService.GetLocalGamesAsync().Returns([
            TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)
        ]);
        var vm = CreateSut();

        await vm.LibraryLoadedTask;

        var game = vm.Games.Single();
        game.DownloadStatus.ShouldBe(GameDownloadStatus.UpdateAvailable);
    }

    [Fact]
    public async Task LoadGames_WhenLocalVersionMatchesRemote_FlagsItAsDownloaded()
    {
        var id = Guid.NewGuid();
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Demo", version: "1.0.0", id: id)
        ]));
        _contentService.GetLocalGamesAsync().Returns([
            TestData.LocalGame(name: "Demo", version: "1.0.0", id: id)
        ]);
        var vm = CreateSut();

        await vm.LibraryLoadedTask;

        vm.Games.Single().DownloadStatus.ShouldBe(GameDownloadStatus.Downloaded);
    }

    [Fact]
    public async Task LoadGames_WhenGameNotInstalledLocally_LeavesStatusAsAvailable()
    {
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Fresh", version: "1.0.0")
        ]));
        var vm = CreateSut();

        await vm.LibraryLoadedTask;

        vm.Games.Single().DownloadStatus.ShouldBe(GameDownloadStatus.Available);
    }

    [Fact]
    public async Task LoadGames_AppliesPlaytimesFromContentService()
    {
        var id = Guid.NewGuid();
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Demo", id: id)
        ]));
        _contentService.GetAllPlaytimesAsync().Returns(new Dictionary<Guid, int> { [id] = 42 });
        var vm = CreateSut();

        await vm.LibraryLoadedTask;

        vm.Games.Single().PlaytimeMinutes.ShouldBe(42);
    }

    [Fact]
    public async Task IsEmpty_WhenServerReturnsNoGames_ReturnsTrueAfterLoad()
    {
        var vm = CreateSut();

        await vm.LibraryLoadedTask;

        vm.IsEmpty.ShouldBeTrue();
        vm.IsListVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task IsListVisible_WhenServerReturnsGames_ReturnsTrueAndIsEmptyIsFalse()
    {
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([TestData.Game()]));
        var vm = CreateSut();

        await vm.LibraryLoadedTask;

        vm.IsListVisible.ShouldBeTrue();
        vm.IsEmpty.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshAsync_RequestsGamesAgain_FromContentService()
    {
        var vm = CreateSut();
        await vm.LibraryLoadedTask;
        _contentService.ClearReceivedCalls();

        await vm.RefreshAsync();

        await _contentService.Received(1).GetGamesAsync(Arg.Any<bool>());
    }

    [Fact]
    public void StartDownloadCommand_WhenAlreadyDownloading_ReturnsImmediatelyAndDoesNothing()
    {
        var vm = CreateSut();
        _globalViewModel.IsDownloading = true;
        var args = new GameDownloadArgs("any-game", "1.0.0", "/x");

        vm.StartDownloadCommand.Execute(args);

        _contentService.DidNotReceive().IsServerActionBlockedAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void PauseDownloadCommand_WhenNoActiveDownload_DoesNotThrow()
    {
        var vm = CreateSut();

        var act = () => vm.PauseDownloadCommand.Execute(null);

        Should.NotThrow(act);
    }


    [Fact]
    public async Task ResumingPausedGame_ContinuesItsOwnDownload_NotAnotherPausedGame()
    {
        InitEnglishStrings();
        var calls = new List<(string Url, string Dest)>();
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                calls.Add((ci.ArgAt<string>(0), ci.ArgAt<string>(1)));
                return Task.FromResult(DownloadResult.Cancelled());
            });
        _settingsService.GetGamesRootDirectory().Returns(Path.Combine(Path.GetTempPath(), "LostieLauncherTests-root"));
        _contentService.GetGameDirectory(Arg.Any<string>())
            .Returns(ci => Path.Combine(Path.GetTempPath(), "LostieLauncherTests-extract", ci.Arg<string>()!));
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Alpha", version: "1.0.0"),
            TestData.Game(name: "Bravo", version: "1.0.0"),
        ]));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        var argsA = new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip");
        var argsB = new GameDownloadArgs("bravo", "1.0.0", "/b/bravo.zip");

        await vm.StartUpdateCommand.ExecuteAsync(argsA);
        await vm.StartUpdateCommand.ExecuteAsync(argsB);

        vm.Games.Single(g => g.GameId == "alpha").DownloadStatus.ShouldBe(GameDownloadStatus.Paused);
        vm.Games.Single(g => g.GameId == "bravo").DownloadStatus.ShouldBe(GameDownloadStatus.Paused);

        calls.Clear();
        await vm.StartDownloadCommand.ExecuteAsync(argsA);

        calls.ShouldHaveSingleItem();
        calls[0].Url.ShouldBe("https://download.test/a/alpha.zip");
        calls[0].Url.ShouldNotContain("bravo");
        calls[0].Dest.ShouldContain("alpha.");
    }

    [Fact]
    public async Task PauseDownloadCommand_PausesActiveDownload_FreesTheGlobalGuard_AndKeepsItResumable()
    {
        InitEnglishStrings();
        var fetches = 0;
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(async ci =>
            {
                fetches++;
                if (fetches == 1)
                {
                    var ct = ci.ArgAt<CancellationToken>(3);
                    try { await Task.Delay(Timeout.Infinite, ct); }
                    catch (OperationCanceledException) { }
                }
                return DownloadResult.Cancelled();
            });
        _settingsService.GetGamesRootDirectory().Returns(Path.Combine(Path.GetTempPath(), "LostieLauncherTests-root"));
        _contentService.GetGameDirectory(Arg.Any<string>())
            .Returns(ci => Path.Combine(Path.GetTempPath(), "LostieLauncherTests-extract", ci.Arg<string>()!));
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;
        var args = new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip");

        var downloadTask = vm.StartUpdateCommand.ExecuteAsync(args);
        var game = vm.Games.Single();
        game.DownloadStatus.ShouldBe(GameDownloadStatus.Downloading);
        _globalViewModel.IsDownloading.ShouldBeTrue();

        vm.PauseDownloadCommand.Execute("alpha");
        await downloadTask;

        game.DownloadStatus.ShouldBe(GameDownloadStatus.Paused);
        _globalViewModel.IsDownloading.ShouldBeFalse();

        await vm.StartDownloadCommand.ExecuteAsync(args);
        fetches.ShouldBe(2);
    }

    [Fact]
    public async Task DownloadFinishing_ReleasesTheGlobalGuard_SoFurtherDownloadsArePossible()
    {
        InitEnglishStrings();
        var fetches = 0;
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                fetches++;
                return Task.FromResult(DownloadResult.Succeeded());
            });
        _settingsService.GetGamesRootDirectory().Returns(Path.Combine(Path.GetTempPath(), "LostieLauncherTests-root"));
        _contentService.GetGameDirectory(Arg.Any<string>())
            .Returns(ci => Path.Combine(Path.GetTempPath(), "LostieLauncherTests-extract", ci.Arg<string>()!));
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;
        var args = new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip");

        await vm.StartUpdateCommand.ExecuteAsync(args);

        _globalViewModel.IsDownloading.ShouldBeFalse();
        await vm.StartUpdateCommand.ExecuteAsync(args);
        fetches.ShouldBe(2);
    }

    [Fact]
    public async Task StartUpdate_WhenTheDownloadDirectoryCannotFinalizeFiles_NeverStartsTheTransfer()
    {
        InitEnglishStrings();
        var root = Path.Combine(Path.GetTempPath(), "LostieLauncherTests-root");
        _settingsService.GetGamesRootDirectory().Returns(root);
        _contentService.GetGameDirectory(Arg.Any<string>())
            .Returns(ci => Path.Combine(Path.GetTempPath(), "LostieLauncherTests-extract", ci.Arg<string>()!));
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]));
        _downloadLocation.Probe(Arg.Any<string>())
            .Returns(ci => new DirectoryProbeResult(DirectoryProbeOutcome.CannotRename, ci.Arg<string>(), "UnauthorizedAccessException: Access to the path is denied."));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;
        var game = vm.Games.Single();
        var statusBefore = game.DownloadStatus;

        await vm.StartUpdateCommand.ExecuteAsync(new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip"));

        await _downloadService.DidNotReceive().DownloadAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>());
        _downloadLocationNotifier.Received(1).NotifyDirectoryNotUsable(
            Arg.Is<DirectoryProbeResult>(r => r.Outcome == DirectoryProbeOutcome.CannotRename));
        game.DownloadStatus.ShouldBe(statusBefore);
        game.DownloadProgressValue.ShouldBe(0);
        _globalViewModel.IsDownloading.ShouldBeFalse();
    }

    [Fact]
    public async Task StartUpdate_ProbesTheFolderTheArchiveIsFinalizedIn()
    {
        InitEnglishStrings();
        var root = Path.Combine(Path.GetTempPath(), "LostieLauncherTests-root");
        _settingsService.GetGamesRootDirectory().Returns(root);
        _contentService.GetGameDirectory(Arg.Any<string>())
            .Returns(ci => Path.Combine(Path.GetTempPath(), "LostieLauncherTests-extract", ci.Arg<string>()!));
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]));
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(DownloadResult.Cancelled()));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        await vm.StartUpdateCommand.ExecuteAsync(new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip"));

        _downloadLocation.Received(1).Probe(Path.Combine(root, ".downloads"));
    }

    [Fact]
    public async Task StartUpdate_WhenExtractionParentDirectoryIsNotUsable_BlocksBeforeTransfer()
    {
        InitEnglishStrings();
        using var root = new TempDirectoryFixture("preflight-extract-parent");
        var gamesRoot = root.Path;
        var extractDir = Path.Combine(gamesRoot, "Alpha");
        _settingsService.GetGamesRootDirectory().Returns(gamesRoot);
        _contentService.GetGameDirectory("Alpha").Returns(extractDir);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]));
        _downloadLocation.Probe(gamesRoot)
            .Returns(new DirectoryProbeResult(DirectoryProbeOutcome.CannotWrite, gamesRoot, "denied"));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        await vm.StartUpdateCommand.ExecuteAsync(new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip"));

        await _downloadService.DidNotReceive().DownloadAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>());
        _downloadLocationNotifier.Received(1).NotifyDirectoryNotUsable(
            Arg.Is<DirectoryProbeResult>(r => r.Directory == gamesRoot && r.Outcome == DirectoryProbeOutcome.CannotWrite));
    }

    [Fact]
    public async Task StartUpdate_WhenExistingGameDirectoryIsNotUsable_BlocksBeforeTransfer()
    {
        InitEnglishStrings();
        using var root = new TempDirectoryFixture("preflight-existing-game");
        var gamesRoot = root.Path;
        var extractDir = Directory.CreateDirectory(Path.Combine(gamesRoot, "Alpha")).FullName;
        _settingsService.GetGamesRootDirectory().Returns(gamesRoot);
        _contentService.GetGameDirectory("Alpha").Returns(extractDir);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]));
        _downloadLocation.Probe(extractDir)
            .Returns(new DirectoryProbeResult(DirectoryProbeOutcome.CannotWrite, extractDir, "denied"));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        await vm.StartUpdateCommand.ExecuteAsync(new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip"));

        await _downloadService.DidNotReceive().DownloadAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>());
        _downloadLocationNotifier.Received(1).NotifyDirectoryNotUsable(
            Arg.Is<DirectoryProbeResult>(r => r.Directory == extractDir && r.Outcome == DirectoryProbeOutcome.CannotWrite));
    }

    [Fact]
    public async Task StartUpdate_WhenGameDirectoryDoesNotExistYet_ProbesDownloadsAndParentWithoutProbingGameFolder()
    {
        InitEnglishStrings();
        using var root = new TempDirectoryFixture("preflight-fresh-game");
        var gamesRoot = root.Path;
        var extractDir = Path.Combine(gamesRoot, "Alpha");
        _settingsService.GetGamesRootDirectory().Returns(gamesRoot);
        _contentService.GetGameDirectory("Alpha").Returns(extractDir);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]));
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(DownloadResult.Cancelled()));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        await vm.StartUpdateCommand.ExecuteAsync(new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip"));

        _downloadLocation.Received(1).Probe(Path.Combine(gamesRoot, ".downloads"));
        _downloadLocation.Received(1).Probe(gamesRoot);
        _downloadLocation.DidNotReceive().Probe(extractDir);
    }

    [Fact]
    public async Task ResumingPausedGame_RunsThePreFlightAgain()
    {
        InitEnglishStrings();
        var root = Path.Combine(Path.GetTempPath(), "LostieLauncherTests-root");
        _settingsService.GetGamesRootDirectory().Returns(root);
        _contentService.GetGameDirectory(Arg.Any<string>())
            .Returns(ci => Path.Combine(Path.GetTempPath(), "LostieLauncherTests-extract", ci.Arg<string>()!));
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]));
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(DownloadResult.Cancelled()));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;
        var args = new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip");
        await vm.StartUpdateCommand.ExecuteAsync(args);
        vm.Games.Single().DownloadStatus.ShouldBe(GameDownloadStatus.Paused);

        _downloadLocation.ClearReceivedCalls();
        _downloadService.ClearReceivedCalls();
        _downloadLocation.Probe(Arg.Any<string>())
            .Returns(ci => new DirectoryProbeResult(DirectoryProbeOutcome.CannotRename, ci.Arg<string>(), "denied"));

        await vm.StartDownloadCommand.ExecuteAsync(args);

        _downloadLocation.Received(1).Probe(Arg.Any<string>());
        await _downloadService.DidNotReceive().DownloadAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>());
        vm.Games.Single().DownloadStatus.ShouldBe(GameDownloadStatus.Paused);
    }

    [Fact]
    public async Task ExecuteDownload_WhenSomethingThrowsMidFlight_StillReleasesTheGlobalGuard()
    {
        InitEnglishStrings();
        var attempts = 0;
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns<Task<DownloadResult>>(_ => { attempts++; throw new IOException("boom"); });
        _settingsService.GetGamesRootDirectory().Returns(Path.Combine(Path.GetTempPath(), "LostieLauncherTests-root"));
        _contentService.GetGameDirectory(Arg.Any<string>())
            .Returns(ci => Path.Combine(Path.GetTempPath(), "LostieLauncherTests-extract", ci.Arg<string>()!));
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;
        var args = new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip");

        await Should.ThrowAsync<IOException>(() => vm.StartUpdateCommand.ExecuteAsync(args));

        _globalViewModel.IsDownloading.ShouldBeFalse();

        await Should.ThrowAsync<IOException>(() => vm.StartUpdateCommand.ExecuteAsync(args));
        attempts.ShouldBe(2);
    }

    [Fact]
    public async Task VerifyIntegrity_WhenArchiveMatchesExpectedHash_ReturnsTrue()
    {
        var bytes = new byte[] { 1, 2, 3, 4, 5 };
        using var archive = new MemoryStream(bytes);

        var ok = await LibraryViewModel.VerifyIntegrityAsync(TestData.Game(), archive, Convert.ToHexString(SHA256.HashData(bytes)));

        ok.ShouldBeTrue();
    }

    [Fact]
    public async Task VerifyIntegrity_IsCaseInsensitive_AcceptsLowercaseHash()
    {
        var bytes = new byte[] { 9, 8, 7 };
        using var archive = new MemoryStream(bytes);

        var ok = await LibraryViewModel.VerifyIntegrityAsync(TestData.Game(), archive, Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant());

        ok.ShouldBeTrue();
    }

    [Theory]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("not-a-sha256")]
    public async Task VerifyIntegrity_WhenHashDiffersOrIsNotAValidSha256_FailsClosed(string? expectedHash)
    {
        using var archive = new MemoryStream([1, 2, 3]);

        var ok = await LibraryViewModel.VerifyIntegrityAsync(TestData.Game(), archive, expectedHash);

        ok.ShouldBeFalse();
    }

    [Fact]
    public async Task VerifyIntegrity_WhenCancelledWhileHashing_StopsBeforeReadingTheWholeArchive()
    {
        using var cts = new CancellationTokenSource();
        using var archive = new CancelAfterFirstReadStream(new byte[4 * 1024 * 1024], cts);

        await Should.ThrowAsync<OperationCanceledException>(() => LibraryViewModel.VerifyIntegrityAsync(TestData.Game(), archive, new string('a', 64), cts.Token));

        archive.Position.ShouldBeLessThan(archive.Length);
    }

    private sealed class CancelAfterFirstReadStream(byte[] data, CancellationTokenSource cts) : MemoryStream(data)
    {
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var read = await base.ReadAsync(buffer, cancellationToken);
            await cts.CancelAsync();
            return read;
        }
    }

    [Fact]
    public void IsValidSpecialVersionConfig_WithValidArchivoHashAndVersion_ReturnsTrue()
    {
        var config = new SpecialVersionConfig
        {
            Archivo = "game.zip",
            Sha256 = new string('A', 64),
            Version = "1.0.0",
        };

        LibraryViewModel.IsValidSpecialVersionConfig(config).ShouldBeTrue();
    }

    [Fact]
    public void IsValidSpecialVersionConfig_WithEmptySha256_ReturnsFalse()
    {
        var config = new SpecialVersionConfig
        {
            Archivo = "game.zip",
            Sha256 = string.Empty,
            Version = "1.0.0",
        };

        LibraryViewModel.IsValidSpecialVersionConfig(config).ShouldBeFalse();
    }

    [Fact]
    public void IsValidSpecialVersionConfig_WithMalformedSha256_ReturnsFalse()
    {
        var config = new SpecialVersionConfig
        {
            Archivo = "game.zip",
            Sha256 = "abc",
            Version = "1.0.0",
        };

        LibraryViewModel.IsValidSpecialVersionConfig(config).ShouldBeFalse();
    }

    [Fact]
    public void GetSpecialVersionConfigErrorMessage_WhenNotFound_ReturnsKeyNotFoundMessage()
    {
        var strings = new Eng();

        var error = LibraryViewModel.GetSpecialVersionConfigErrorMessage(SpecialVersionConfigOutcome.NotFound, strings);

        error.ShouldNotBeNull();
        error.Value.Title.ShouldBe(strings.DownloadKeyNotFoundTitle);
        error.Value.Message.ShouldBe(strings.DownloadKeyNotFoundMessage);
    }

    [Fact]
    public void GetSpecialVersionConfigErrorMessage_WhenNetworkError_ReturnsDownloadErrorNotKeyNotFound()
    {
        var strings = new Eng();

        var error = LibraryViewModel.GetSpecialVersionConfigErrorMessage(SpecialVersionConfigOutcome.NetworkError, strings);

        error.ShouldNotBeNull();
        error.Value.Title.ShouldBe(strings.DownloadErrorTitle);
        error.Value.Message.ShouldBe(strings.DownloadErrorMessage);
        error.Value.Title.ShouldNotBe(strings.DownloadKeyNotFoundTitle);
    }

    [Fact]
    public void GetSpecialVersionConfigErrorMessage_WhenInvalidResponse_ReturnsDownloadError()
    {
        var strings = new Eng();

        var error = LibraryViewModel.GetSpecialVersionConfigErrorMessage(SpecialVersionConfigOutcome.InvalidResponse, strings);

        error.ShouldNotBeNull();
        error.Value.Title.ShouldBe(strings.DownloadErrorTitle);
        error.Value.Message.ShouldBe(strings.DownloadErrorMessage);
    }

    [Fact]
    public void GetSpecialVersionConfigErrorMessage_WhenCancelled_ReturnsNull()
    {
        var strings = new Eng();

        LibraryViewModel.GetSpecialVersionConfigErrorMessage(SpecialVersionConfigOutcome.Cancelled, strings).ShouldBeNull();
    }

    [Fact]
    public void GetSpecialVersionConfigErrorMessage_WhenSuccess_ReturnsNull()
    {
        var strings = new Eng();

        LibraryViewModel.GetSpecialVersionConfigErrorMessage(SpecialVersionConfigOutcome.Success, strings).ShouldBeNull();
    }

    [Fact]
    public async Task ResolveSpecialVersionConfigAsync_ForwardsCancellationToken()
    {
        const string key = "SECR-1234-ABCD-5678-WXYZ";
        var game = TestData.Game(name: "Demo", version: "1.0.0", id: Guid.NewGuid());
        var strings = new Eng();
        using var cts = new CancellationTokenSource();
        _downloadService.FetchSpecialVersionConfigAsync(key, cts.Token).Returns(SpecialVersionConfigResult.Cancelled());
        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        await vm.ResolveSpecialVersionConfigAsync(game, key, strings, cts.Token);

        await _downloadService.Received(1).FetchSpecialVersionConfigAsync(key, cts.Token);
    }

    [Fact]
    public async Task ResolveSpecialVersionConfigAsync_NeverLogsKeyOrUntrustedArchivo_AndLogsGameIdOnInvalidConfig()
    {
        const string key = "SECR-1234-ABCD-5678-WXYZ";
        const string hostileArchivo = "../evil.zip\n2026-11-30 12:00:00 [INFO] -> Forged";
        var gameId = Guid.NewGuid();
        var game = TestData.Game(name: "Demo", version: "1.0.0", id: gameId);
        var strings = new Eng();
        var entries = new List<(string Level, string Line)>();
        using var capture = Logs.Capture((level, line) => entries.Add((level, line)));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        _downloadService.FetchSpecialVersionConfigAsync(key, Arg.Any<CancellationToken>())
            .Returns(SpecialVersionConfigResult.Success(new SpecialVersionConfig
            {
                Archivo = hostileArchivo,
                Sha256 = new string('a', 64),
                Version = "1.0.0",
                JuegoPrincipal = gameId,
                Tipo = "beta",
            }));
        var (invalidConfig, invalidError) = await vm.ResolveSpecialVersionConfigAsync(game, key, strings);

        invalidConfig.ShouldBeNull();
        invalidError.ShouldNotBeNull();
        invalidError.Value.Title.ShouldBe(strings.DownloadKeyNotFoundTitle);

        _downloadService.FetchSpecialVersionConfigAsync(key, Arg.Any<CancellationToken>())
            .Returns(SpecialVersionConfigResult.Success(new SpecialVersionConfig
            {
                Archivo = "game.zip",
                Sha256 = new string('a', 64),
                Version = "1.0.0",
                JuegoPrincipal = Guid.NewGuid(),
                Tipo = "beta",
            }));
        var (mismatchConfig, mismatchError) = await vm.ResolveSpecialVersionConfigAsync(game, key, strings);

        mismatchConfig.ShouldBeNull();
        mismatchError.ShouldNotBeNull();
        mismatchError.Value.Title.ShouldBe(strings.DownloadKeyMismatchTitle);

        _downloadService.FetchSpecialVersionConfigAsync(key, Arg.Any<CancellationToken>())
            .Returns(SpecialVersionConfigResult.NotFound());
        var (notFoundConfig, notFoundError) = await vm.ResolveSpecialVersionConfigAsync(game, key, strings);

        notFoundConfig.ShouldBeNull();
        notFoundError.ShouldNotBeNull();
        notFoundError.Value.Title.ShouldBe(strings.DownloadKeyNotFoundTitle);

        entries.ShouldNotBeEmpty();
        entries.ShouldAllBe(entry => !entry.Line.Contains(key, StringComparison.OrdinalIgnoreCase));
        entries.ShouldAllBe(entry => !entry.Line.Contains("evil.zip", StringComparison.OrdinalIgnoreCase));
        entries.ShouldContain(entry => entry.Level == "ERROR" && entry.Line.Contains(game.GameId, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(SpecialVersionConfigOutcome.NotFound)]
    [InlineData(SpecialVersionConfigOutcome.InvalidResponse)]
    [InlineData(SpecialVersionConfigOutcome.NetworkError)]
    [InlineData(SpecialVersionConfigOutcome.Cancelled)]
    public async Task ResolveSpecialVersionConfigAsync_OnNonSuccessOutcome_LogsGameIdAtInfoOrErrorWithoutKey(SpecialVersionConfigOutcome outcome)
    {
        const string key = "SECR-1234-ABCD-5678-WXYZ";
        var game = TestData.Game(name: "Demo", version: "1.0.0", id: Guid.NewGuid());
        var strings = new Eng();
        var result = outcome switch
        {
            SpecialVersionConfigOutcome.NotFound => SpecialVersionConfigResult.NotFound(),
            SpecialVersionConfigOutcome.InvalidResponse => SpecialVersionConfigResult.InvalidResponse(),
            SpecialVersionConfigOutcome.NetworkError => SpecialVersionConfigResult.NetworkError(),
            SpecialVersionConfigOutcome.Cancelled => SpecialVersionConfigResult.Cancelled(),
            _ => throw new ArgumentOutOfRangeException(nameof(outcome)),
        };
        _downloadService.FetchSpecialVersionConfigAsync(key, Arg.Any<CancellationToken>()).Returns(result);

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        var entries = new List<(string Level, string Line)>();
        using var capture = Logs.Capture((level, line) => entries.Add((level, line)));

        var (config, _) = await vm.ResolveSpecialVersionConfigAsync(game, key, strings);

        config.ShouldBeNull();
        entries.ShouldAllBe(entry => !entry.Line.Contains(key, StringComparison.OrdinalIgnoreCase));
        entries.ShouldContain(entry =>
            (entry.Level == "INFO" || entry.Level == "ERROR") &&
            entry.Line.Contains(game.GameId, StringComparison.Ordinal));
    }

    [Fact]
    public async Task LoadGames_PurgesTheDownloadsFolderOfPartialsNothingWillEverResume()
    {
        using var root = new TempDirectoryFixture("downloads-purge");
        var downloads = Directory.CreateDirectory(root.Combine(".downloads")).FullName;
        var orphan = Path.Combine(downloads, "removed-game.abc123.zip.part");
        var resumable = Path.Combine(downloads, "demo.abc123.zip.part");
        File.WriteAllText(orphan, "4 GiB of nobody's business");
        File.WriteAllText(resumable, "still resumable");

        _settingsService.GetGamesRootDirectory().Returns(root.Path);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([TestData.Game(name: "Demo", version: "1.0.0")]));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        File.Exists(orphan).ShouldBeFalse();
        File.Exists(resumable).ShouldBeTrue();
    }

    [Fact]
    public async Task LoadGames_WhenCacheMaxAgeIsOverridden_PurgesOnlyFilesOlderThanThatLimit()
    {
        using var root = new TempDirectoryFixture("downloads-custom-max-age");
        var downloads = Directory.CreateDirectory(root.Combine(".downloads")).FullName;
        var stale = Path.Combine(downloads, "demo.old.zip.part");
        var recent = Path.Combine(downloads, "demo.recent.zip.part");
        File.WriteAllText(stale, "stale partial");
        File.WriteAllText(recent, "resumable partial");
        var now = DateTime.UtcNow;
        File.SetLastWriteTimeUtc(stale, now.AddDays(-3));
        File.SetLastWriteTimeUtc(recent, now.AddDays(-1));
        _settingsService.GetGamesRootDirectory().Returns(root.Path);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([TestData.Game(name: "Demo")]));

        var vm = CreateSut(_downloadOptions with { CacheMaxAge = TimeSpan.FromDays(2) });
        await vm.LibraryLoadedTask;

        File.Exists(stale).ShouldBeFalse();
        File.Exists(recent).ShouldBeTrue();
    }

    [Fact]
    public async Task LoadGames_WhenTheCatalogCameBackEmpty_LeavesTheDownloadsFolderAlone()
    {
        using var root = new TempDirectoryFixture("downloads-purge-offline");
        var downloads = Directory.CreateDirectory(root.Combine(".downloads")).FullName;
        var resumable = Path.Combine(downloads, "demo.abc123.zip.part");
        File.WriteAllText(resumable, "still resumable");

        _settingsService.GetGamesRootDirectory().Returns(root.Path);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([]));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        File.Exists(resumable).ShouldBeTrue();
    }

    private static IStrings InitEnglishStrings() =>
        TestData.SettingsViewModel(new AppSettings { Language = AppLanguage.Eng }).Strings;

    private async Task<(LibraryViewModel Vm, List<(string Title, string Message)> Dialogs, IStrings Strings)> SetupInstallTestAsync(
        string rootPath,
        string extractDir,
        string version,
        byte[] payload,
        Action? onDownload = null,
        string? sha256 = null)
    {
        var strings = InitEnglishStrings();
        var game = TestData.Game(name: "Alpha", version: version, sha256: sha256 ?? Convert.ToHexString(SHA256.HashData(payload)));

        _settingsService.GetGamesRootDirectory().Returns(rootPath);
        _contentService.GetGameDirectory("Alpha").Returns(extractDir);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([game]));
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(async ci =>
            {
                onDownload?.Invoke();
                var dest = ci.ArgAt<string>(1);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                await File.WriteAllBytesAsync(dest, payload);
                return DownloadResult.Succeeded();
            });

        var dialogs = new List<(string Title, string Message)>();
        _messageDialog.When(dialog => dialog.Show(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<MessageDialogIcon>()))
            .Do(call => dialogs.Add((call.ArgAt<string>(0), call.ArgAt<string>(1))));
        var vm = CreateSut();
        await vm.LibraryLoadedTask;
        return (vm, dialogs, strings);
    }

    [Theory]
    [InlineData(typeof(JsonException))]
    [InlineData(typeof(UnauthorizedAccessException))]
    [InlineData(typeof(IOException))]
    public async Task FreshInstall_WhenRegisterGameFails_RollsBackFolderDoesNotEmitGameInstalledAndShowsInstallationError(Type exceptionType)
    {
        using var root = new TempDirectoryFixture("install-register-fail-fresh");
        var extractDir = root.Combine("Alpha");
        _contentService.RegisterGameAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>())
            .Returns<Task>(_ => throw (Exception)Activator.CreateInstance(exceptionType)!);

        var (vm, dialogs, strings) = await SetupInstallTestAsync(root.Path, extractDir, "1.0.0", TestData.ZipWithSingleEntry("Game.exe", "game-binary"));

        var gameInstalledRaised = false;
        vm.GameInstalled += (_, _, _) => gameInstalledRaised = true;
        var args = new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip");

        await vm.StartSessionAsync(vm.Games.Single(), args, "https://download.test/a/alpha.zip", specialConfig: null, isUpdate: false);

        vm.Games.Single().DownloadStatus.ShouldBe(GameDownloadStatus.Available);
        vm.Games.Single().DownloadProgressValue.ShouldBe(0);
        gameInstalledRaised.ShouldBeFalse();
        Directory.Exists(extractDir).ShouldBeFalse();
        dialogs.ShouldHaveSingleItem();
        dialogs[0].Title.ShouldBe(strings.InstallationErrorTitle);
        dialogs[0].Message.ShouldBe(strings.InstallationErrorMessage);
        dialogs[0].Title.ShouldNotBe(strings.DownloadErrorTitle);
        dialogs[0].Title.ShouldNotBe(strings.DownloadPermissionDeniedTitle);
    }

    [Theory]
    [InlineData(typeof(JsonException))]
    [InlineData(typeof(UnauthorizedAccessException))]
    public async Task UpdateInstall_WhenRegisterGameFails_KeepsExtractedFolderDoesNotEmitGameInstalledAndShowsInstallationError(Type exceptionType)
    {
        using var root = new TempDirectoryFixture("install-register-fail-update");
        var extractDir = Directory.CreateDirectory(root.Combine("Alpha")).FullName;
        await File.WriteAllTextAsync(Path.Combine(extractDir, "Game.exe"), "v1-binary");
        _contentService.RegisterGameAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>())
            .Returns<Task>(_ => throw (Exception)Activator.CreateInstance(exceptionType)!);

        var (vm, dialogs, strings) = await SetupInstallTestAsync(root.Path, extractDir, "2.0.0", TestData.ZipWithSingleEntry("Game.exe", "v2-binary"));

        var gameInstalledRaised = false;
        vm.GameInstalled += (_, _, _) => gameInstalledRaised = true;
        var args = new GameDownloadArgs("alpha", "2.0.0", "/a/alpha.zip");

        await vm.StartSessionAsync(vm.Games.Single(), args, "https://download.test/a/alpha.zip", specialConfig: null, isUpdate: true);

        vm.Games.Single().DownloadStatus.ShouldBe(GameDownloadStatus.UpdateAvailable);
        gameInstalledRaised.ShouldBeFalse();
        Directory.Exists(extractDir).ShouldBeTrue();
        (await File.ReadAllTextAsync(Path.Combine(extractDir, "Game.exe"))).ShouldBe("v2-binary");
        dialogs.ShouldHaveSingleItem();
        dialogs[0].Title.ShouldBe(strings.InstallationErrorTitle);
        dialogs[0].Message.ShouldBe(strings.InstallationErrorMessage);
    }

    [Fact]
    public async Task ExtractionFailure_WhenArchiveIsCorrupt_ShowsInstallationErrorInsteadOfDownloadError()
    {
        using var root = new TempDirectoryFixture("install-corrupt-zip");
        var extractDir = root.Combine("Alpha");

        var (vm, dialogs, strings) = await SetupInstallTestAsync(root.Path, extractDir, "1.0.0", "not-a-zip"u8.ToArray());

        var args = new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip");
        await vm.StartSessionAsync(vm.Games.Single(), args, "https://download.test/a/alpha.zip", specialConfig: null, isUpdate: false);

        vm.Games.Single().DownloadStatus.ShouldBe(GameDownloadStatus.Available);
        await _contentService.DidNotReceive().RegisterGameAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>());
        dialogs.ShouldHaveSingleItem();
        dialogs[0].Title.ShouldBe(strings.InstallationErrorTitle);
        dialogs[0].Message.ShouldBe(strings.InstallationErrorMessage);
        dialogs[0].Title.ShouldNotBe(strings.DownloadErrorTitle);
    }

    [Fact]
    public async Task ExtractionFailure_WhenPermissionsRevokedDuringDownload_ShowsPermissionDeniedDialog()
    {
        using var root = new TempDirectoryFixture("install-perm-revoked");
        var extractDir = Directory.CreateDirectory(root.Combine("Alpha")).FullName;
        var lockedFile = Path.Combine(extractDir, "Game.exe");
        await File.WriteAllTextAsync(lockedFile, "v1-binary");

        var downloadStarted = false;
        _downloadLocation.Probe(extractDir)
            .Returns(_ => downloadStarted
                ? new DirectoryProbeResult(DirectoryProbeOutcome.CannotWrite, extractDir, "denied")
                : DirectoryProbeResult.Usable(extractDir));

        var (vm, dialogs, strings) = await SetupInstallTestAsync(
            root.Path,
            extractDir,
            "2.0.0",
            TestData.ZipWithSingleEntry("Game.exe", "game-binary"),
            onDownload: () => downloadStarted = true);

        using var handle = new FileStream(lockedFile, FileMode.Open, FileAccess.Read, FileShare.None);
        var args = new GameDownloadArgs("alpha", "2.0.0", "/a/alpha.zip");
        await vm.StartSessionAsync(vm.Games.Single(), args, "https://download.test/a/alpha.zip", specialConfig: null, isUpdate: true);

        dialogs.ShouldHaveSingleItem();
        dialogs[0].Title.ShouldBe(strings.DownloadPermissionDeniedTitle);
        dialogs[0].Message.ShouldBe(strings.DownloadPermissionDeniedMessage);
    }

    [Fact]
    public async Task ExtractionFailure_WhenExistingFileIsLockedButFolderIsWritable_ShowsInstallationErrorNotPermissionDenied()
    {
        using var root = new TempDirectoryFixture("install-locked-file");
        var extractDir = Directory.CreateDirectory(root.Combine("Alpha")).FullName;
        var lockedFile = Path.Combine(extractDir, "Game.exe");
        await File.WriteAllTextAsync(lockedFile, "v1-binary");

        var (vm, dialogs, strings) = await SetupInstallTestAsync(root.Path, extractDir, "2.0.0", TestData.ZipWithSingleEntry("Game.exe", "game-binary"));

        using var handle = new FileStream(lockedFile, FileMode.Open, FileAccess.Read, FileShare.None);
        var args = new GameDownloadArgs("alpha", "2.0.0", "/a/alpha.zip");
        await vm.StartSessionAsync(vm.Games.Single(), args, "https://download.test/a/alpha.zip", specialConfig: null, isUpdate: true);

        dialogs.ShouldHaveSingleItem();
        dialogs[0].Title.ShouldBe(strings.InstallationErrorTitle);
        dialogs[0].Message.ShouldBe(strings.InstallationErrorMessage);
    }

    [Fact]
    public async Task RetryAfterExtractionFailure_ReusesTheDownloadedArchiveWithoutDownloadingAgain()
    {
        using var root = new TempDirectoryFixture("install-reuse-archive");
        var extractDir = Directory.CreateDirectory(root.Combine("Alpha")).FullName;
        var lockedFile = Path.Combine(extractDir, "Game.exe");
        await File.WriteAllTextAsync(lockedFile, "v1-binary");
        var (vm, dialogs, strings) = await SetupInstallTestAsync(root.Path, extractDir, "2.0.0", TestData.ZipWithSingleEntry("Game.exe", "v2-binary"));
        var args = new GameDownloadArgs("alpha", "2.0.0", "/a/alpha.zip");
        using (new FileStream(lockedFile, FileMode.Open, FileAccess.Read, FileShare.None))
            await vm.StartSessionAsync(vm.Games.Single(), args, "https://download.test/a/alpha.zip", specialConfig: null, isUpdate: true);
        dialogs.ShouldHaveSingleItem().Title.ShouldBe(strings.InstallationErrorTitle);

        await vm.StartSessionAsync(vm.Games.Single(), args, "https://download.test/a/alpha.zip", specialConfig: null, isUpdate: true);

        await _downloadService.Received(1).DownloadAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>());
        vm.Games.Single().DownloadStatus.ShouldBe(GameDownloadStatus.Downloaded);
        (await File.ReadAllTextAsync(lockedFile)).ShouldBe("v2-binary");
        Directory.EnumerateFiles(root.Combine(".downloads")).ShouldBeEmpty();
        dialogs.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task ReusedArchive_WhenItDoesNotMatchTheExpectedHash_DownloadsItAgainWithoutShowingAnError()
    {
        using var root = new TempDirectoryFixture("install-reuse-stale-archive");
        var extractDir = root.Combine("Alpha");
        var args = new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip");
        var downloads = Directory.CreateDirectory(root.Combine(".downloads")).FullName;
        await File.WriteAllTextAsync(Path.Combine(downloads, DownloadPathUtils.GetZipFileName(args)), "stale-archive");
        var (vm, dialogs, _) = await SetupInstallTestAsync(root.Path, extractDir, "1.0.0", TestData.ZipWithSingleEntry("Game.exe", "game-binary"));

        await vm.StartSessionAsync(vm.Games.Single(), args, "https://download.test/a/alpha.zip", specialConfig: null, isUpdate: false);

        await _downloadService.Received(1).DownloadAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>());
        vm.Games.Single().DownloadStatus.ShouldBe(GameDownloadStatus.Downloaded);
        (await File.ReadAllTextAsync(Path.Combine(extractDir, "Game.exe"))).ShouldBe("game-binary");
        dialogs.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("0000000000000000000000000000000000000000000000000000000000000000")]
    [InlineData("")]
    [InlineData("not-a-sha256")]
    public async Task StartSessionAsync_WhenDownloadHasNoMatchingSha256_RejectsItBeforeExtracting(string sha256)
    {
        using var root = new TempDirectoryFixture("install-hash-rejected");
        var extractDir = Directory.CreateDirectory(root.Combine("Alpha")).FullName;
        await File.WriteAllTextAsync(Path.Combine(extractDir, "Game.exe"), "v1-binary");
        var (vm, dialogs, strings) = await SetupInstallTestAsync(
            root.Path, extractDir, "2.0.0", TestData.ZipWithSingleEntry("Game.exe", "v2-binary"), sha256: sha256);
        var game = vm.Games.Single();
        var phases = new List<GameDownloadStatus>();
        game.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(GameInfo.DownloadStatus)) phases.Add(game.DownloadStatus);
        };

        await vm.StartSessionAsync(game, new GameDownloadArgs("alpha", "2.0.0", "/a/alpha.zip"), "https://download.test/a/alpha.zip", specialConfig: null, isUpdate: true);

        phases.ShouldNotContain(GameDownloadStatus.Extracting);
        dialogs.ShouldBe([(strings.HashMismatchTitle, strings.HashMismatchMessage)]);
        (await File.ReadAllTextAsync(Path.Combine(extractDir, "Game.exe"))).ShouldBe("v1-binary");
        Directory.EnumerateFiles(root.Combine(".downloads")).ShouldBeEmpty();
        await _manifestStore.DidNotReceive().WriteAsync(Arg.Any<InstalledGameManifest>(), Arg.Any<CancellationToken>());
        await _contentService.DidNotReceive().RegisterGameAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>());
    }

    [Theory]
    [InlineData(GameDownloadStatus.VerifyingIntegrity)]
    [InlineData(GameDownloadStatus.Extracting)]
    public async Task CancelDownload_WhileInstalling_KeepsThePreviousInstallDeletesTheArchiveAndRestoresTheCard(GameDownloadStatus phase)
    {
        using var root = new TempDirectoryFixture("install-cancel");
        var extractDir = Directory.CreateDirectory(root.Combine("Alpha")).FullName;
        await File.WriteAllTextAsync(Path.Combine(extractDir, "Game.exe"), "v1-binary");
        var (vm, dialogs, strings) = await SetupInstallTestAsync(
            root.Path, extractDir, "2.0.0", TestData.ZipWithSingleEntry("Game.exe", "v2-binary"));
        _messageDialog.Confirm(strings.CancelDownloadConfirmTitle, strings.CancelDownloadConfirmMessage,
            MessageDialogIcon.Information, Arg.Is<CancellationToken>(token => token.CanBeCanceled)).Returns(true);
        var game = vm.Games.Single();
        game.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(GameInfo.DownloadStatus) && game.DownloadStatus == phase) vm.CancelDownloadCommand.Execute("alpha");
        };

        await vm.StartSessionAsync(game, new GameDownloadArgs("alpha", "2.0.0", "/a/alpha.zip"), "https://download.test/a/alpha.zip", specialConfig: null, isUpdate: true);

        _messageDialog.ReceivedCalls().ShouldHaveSingleItem();
        _messageDialog.Received(1).Confirm(strings.CancelDownloadConfirmTitle, strings.CancelDownloadConfirmMessage,
            MessageDialogIcon.Information, Arg.Is<CancellationToken>(token => token.CanBeCanceled));
        game.DownloadStatus.ShouldBe(GameDownloadStatus.UpdateAvailable);
        game.DownloadProgressValue.ShouldBe(0);
        (await File.ReadAllTextAsync(Path.Combine(extractDir, "Game.exe"))).ShouldBe("v1-binary");
        Directory.Exists(extractDir + ".tmp").ShouldBeFalse();
        Directory.EnumerateFiles(root.Combine(".downloads")).ShouldBeEmpty();
        await _contentService.DidNotReceive().RegisterGameAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>());
        _globalViewModel.IsDownloading.ShouldBeFalse();
        dialogs.ShouldBeEmpty();
    }

    [Fact]
    public void IsExtractionPermissionError_WhenUnauthorizedAccessException_ReturnsTrue()
    {
        var vm = CreateSut();

        vm.IsExtractionPermissionError(new UnauthorizedAccessException("denied"), Path.GetTempPath()).ShouldBeTrue();
    }

    [Theory]
    [InlineData(typeof(Esp))]
    [InlineData(typeof(Eng))]
    [InlineData(typeof(Cat))]
    [InlineData(typeof(Eus))]
    [InlineData(typeof(Gal))]
    [InlineData(typeof(Por))]
    [InlineData(typeof(Val))]
    [InlineData(typeof(Fra))]
    public void InstallationAndUninstallRegistryStrings_InEveryLanguage_AreDistinctAndFormatted(Type stringsType)
    {
        var strings = (IStrings)Activator.CreateInstance(stringsType)!;

        strings.InstallationErrorTitle.ShouldNotBeNullOrWhiteSpace();
        strings.InstallationErrorMessage.ShouldNotBeNullOrWhiteSpace();
        strings.InstallationErrorTitle.ShouldNotBe(strings.DownloadErrorTitle);
        strings.InstallationErrorMessage.ShouldNotBe(strings.DownloadErrorMessage);
        strings.UninstallRegistryErrorMessage.ShouldNotBeNullOrWhiteSpace();
        strings.UninstallRegistryErrorMessage.ShouldContain("{0}");
    }

    [Fact]
    public async Task RefreshAsync_WhenCatalogueRequestFails_PreservesPreviouslyLoadedGamesAndShowsOutOfDateWarning()
    {
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Alpha", version: "1.0.0")
        ]));
        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Failed());
        var loaded = await vm.RefreshAsync();

        loaded.ShouldBeFalse();
        vm.Games.ShouldHaveSingleItem();
        vm.Games[0].Nombre.ShouldBe("Alpha");
        vm.IsContentStale.ShouldBeTrue();
        vm.IsOfflineMode.ShouldBeFalse();
        vm.IsOutOfDateWarningVisible.ShouldBeTrue();
        vm.IsListVisible.ShouldBeTrue();
    }

    [Fact]
    public async Task RefreshAsync_WhenMaintenanceBlocksCatalogue_PreservesPreviouslyLoadedGamesAndShowsOfflineBanner()
    {
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Alpha", version: "1.0.0")
        ]));
        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Blocked());
        var loaded = await vm.RefreshAsync();

        loaded.ShouldBeFalse();
        vm.Games.ShouldHaveSingleItem();
        vm.Games[0].Nombre.ShouldBe("Alpha");
        vm.IsContentStale.ShouldBeTrue();
        vm.IsOfflineMode.ShouldBeTrue();
        vm.IsOutOfDateWarningVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshAsync_WhenServerReturnsValidEmptyCatalogue_ClearsPreviouslyLoadedGamesAndClearsWarnings()
    {
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Alpha", version: "1.0.0")
        ]));
        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([]));
        var loaded = await vm.RefreshAsync();

        loaded.ShouldBeTrue();
        vm.Games.ShouldBeEmpty();
        vm.IsEmpty.ShouldBeTrue();
        vm.IsContentStale.ShouldBeFalse();
        vm.IsOfflineMode.ShouldBeFalse();
        vm.IsEmptyUnavailable.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshAsync_WhenFailedRefreshIsFollowedByValidLoad_ClearsWarningsAndUpdatesGames()
    {
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Alpha", version: "1.0.0")
        ]));
        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Failed());
        await vm.RefreshAsync();
        vm.IsOutOfDateWarningVisible.ShouldBeTrue();

        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Bravo", version: "2.0.0")
        ]));
        var loaded = await vm.RefreshAsync();

        loaded.ShouldBeTrue();
        vm.Games.ShouldHaveSingleItem();
        vm.Games[0].Nombre.ShouldBe("Bravo");
        vm.IsContentStale.ShouldBeFalse();
        vm.IsOfflineMode.ShouldBeFalse();
        vm.IsOutOfDateWarningVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshAsync_WhenCatalogueFails_DoesNotPurgeDownloadsCache()
    {
        using var root = new TempDirectoryFixture("downloads-purge-failed");
        var downloads = Directory.CreateDirectory(root.Combine(".downloads")).FullName;
        var resumable = Path.Combine(downloads, "alpha.abc123.zip.part");
        File.WriteAllText(resumable, "still resumable");

        _settingsService.GetGamesRootDirectory().Returns(root.Path);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Alpha", version: "1.0.0")
        ]));
        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        var orphan = Path.Combine(downloads, "removed-game.abc123.zip.part");
        File.WriteAllText(orphan, "keep when refresh fails");
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Failed());
        await vm.RefreshAsync();

        File.Exists(resumable).ShouldBeTrue();
        File.Exists(orphan).ShouldBeTrue();
    }

    [Fact]
    public async Task RefreshAsync_WhenCatalogueFailsAfterLocalChange_UpdatesLocalStatusAndPreservesPausedState()
    {
        InitEnglishStrings();
        var idA = Guid.NewGuid();
        var idB = Guid.NewGuid();
        _settingsService.GetGamesRootDirectory().Returns(Path.Combine(Path.GetTempPath(), "LostieLauncherTests-root"));
        _contentService.GetGameDirectory(Arg.Any<string>())
            .Returns(ci => Path.Combine(Path.GetTempPath(), "LostieLauncherTests-extract", ci.Arg<string>()!));
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(DownloadResult.Cancelled()));
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Alpha", version: "1.0.0", id: idA),
            TestData.Game(name: "Bravo", version: "1.0.0", id: idB)
        ]));
        _contentService.GetLocalGamesAsync().Returns([TestData.LocalGame(name: "Alpha", version: "1.0.0", id: idA)]);

        var vm = CreateSut();
        await vm.LibraryLoadedTask;
        await vm.StartUpdateCommand.ExecuteAsync(new GameDownloadArgs("bravo", "1.0.0", "/b/bravo.zip"));
        vm.Games.Single(g => g.GameId == "alpha").DownloadStatus.ShouldBe(GameDownloadStatus.Downloaded);
        vm.Games.Single(g => g.GameId == "bravo").DownloadStatus.ShouldBe(GameDownloadStatus.Paused);

        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Failed());
        _contentService.GetLocalGamesAsync().Returns([]);
        await vm.RefreshAsync();

        vm.Games.Single(g => g.GameId == "alpha").DownloadStatus.ShouldBe(GameDownloadStatus.Available);
        vm.Games.Single(g => g.GameId == "bravo").DownloadStatus.ShouldBe(GameDownloadStatus.Paused);
    }

    [Fact]
    public async Task InitialLoad_WhenCatalogueFails_MarksEmptyUnavailable()
    {
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Failed());

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        vm.IsEmpty.ShouldBeTrue();
        vm.IsContentStale.ShouldBeTrue();
        vm.IsOfflineMode.ShouldBeFalse();
        vm.IsEmptyUnavailable.ShouldBeTrue();
    }

    [Fact]
    public async Task InitialLoad_WhenMaintenanceBlocks_MarksEmptyUnavailableAndOffline()
    {
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Blocked());

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        vm.IsEmpty.ShouldBeTrue();
        vm.IsContentStale.ShouldBeTrue();
        vm.IsOfflineMode.ShouldBeTrue();
        vm.IsEmptyUnavailable.ShouldBeTrue();
    }

    [Fact]
    public async Task RetryCommand_WhenExecuted_ForcesFlagRefreshRecoversCatalogueAndRaisesRetryCompleted()
    {
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Failed());
        var vm = CreateSut();
        await vm.LibraryLoadedTask;
        _contentService.ClearReceivedCalls();

        var retryCompletedCount = 0;
        vm.RetryCompleted += () => retryCompletedCount++;
        _contentService.GetGamesAsync(true).Returns(CatalogueResult.Loaded([TestData.Game(name: "Alpha")]));

        await vm.RetryCommand.ExecuteAsync(null);

        await _contentService.Received(1).GetGamesAsync(true);
        vm.Games.ShouldHaveSingleItem();
        vm.IsContentStale.ShouldBeFalse();
        vm.IsOfflineMode.ShouldBeFalse();
        retryCompletedCount.ShouldBe(1);
    }

    [Fact]
    public async Task RetryCommand_CanExecute_ReturnsFalseWhileDownloadingOrRefreshing()
    {
        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        vm.RetryCommand.CanExecute(null).ShouldBeTrue();

        _globalViewModel.IsDownloading = true;
        vm.RetryCommand.CanExecute(null).ShouldBeFalse();
        _globalViewModel.IsDownloading = false;
        vm.RetryCommand.CanExecute(null).ShouldBeTrue();

        _globalViewModel.IsRefreshing = true;
        vm.RetryCommand.CanExecute(null).ShouldBeFalse();
        _globalViewModel.IsRefreshing = false;
        vm.RetryCommand.CanExecute(null).ShouldBeTrue();
    }

    [Theory]
    [InlineData("Download")]
    [InlineData("Update")]
    [InlineData("Special")]
    public async Task ServerBackedCommand_WhenMaintenanceIsActive_ShowsDialogOnEveryAttemptAndSetsOfflineMode(string action)
    {
        var strings = InitEnglishStrings();
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Alpha", version: "1.0.0")
        ]));
        _contentService.IsServerActionBlockedAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(true);
        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        var args = new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip");
        Func<Task> invoke = action switch
        {
            "Download" => () => vm.StartDownloadCommand.ExecuteAsync(args),
            "Update" => () => vm.StartUpdateCommand.ExecuteAsync(args),
            _ => () => vm.SwitchToSpecialVersionAsync(args, CancellationToken.None, confirmExecutableLock: true),
        };

        await invoke();
        await invoke();

        _messageDialog.ReceivedCalls().Count().ShouldBe(2);
        _messageDialog.Received(2).Show(strings.ServerActionsUnavailableTitle, strings.ServerActionsUnavailableMessage, MessageDialogIcon.Information);
        vm.IsOfflineMode.ShouldBeTrue();
    }

    [Theory]
    [InlineData(typeof(Esp))]
    [InlineData(typeof(Eng))]
    [InlineData(typeof(Cat))]
    [InlineData(typeof(Eus))]
    [InlineData(typeof(Gal))]
    [InlineData(typeof(Por))]
    [InlineData(typeof(Val))]
    [InlineData(typeof(Fra))]
    public void RetryString_InEveryLanguage_IsNonEmpty(Type stringsType)
    {
        var strings = (IStrings)Activator.CreateInstance(stringsType)!;

        strings.BtnRetry.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task StartSessionAsync_AfterCatalogueReload_UpdatesTheCurrentCardInGames()
    {
        _settingsService.GetGamesRootDirectory().Returns(Path.Combine(Path.GetTempPath(), "LostieLauncherTests-root"));
        _contentService.GetGameDirectory(Arg.Any<string>())
            .Returns(ci => Path.Combine(Path.GetTempPath(), "LostieLauncherTests-extract", ci.Arg<string>()!));
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(DownloadResult.Cancelled()));
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(
            CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]),
            CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;
        var staleCard = vm.Games.Single();

        await vm.RefreshAsync();
        var currentCard = vm.Games.Single();
        ReferenceEquals(staleCard, currentCard).ShouldBeFalse();

        var args = new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip");
        await vm.StartSessionAsync(staleCard, args, "https://download.test/a/alpha.zip", specialConfig: null, isUpdate: false);

        currentCard.DownloadStatus.ShouldBe(GameDownloadStatus.Paused);
        staleCard.DownloadStatus.ShouldBe(GameDownloadStatus.Available);
    }

    [Fact]
    public async Task RefreshAsync_SilentReloadInFlightWhenDownloadStarts_DoesNotReplaceGames()
    {
        InitEnglishStrings();
        _settingsService.GetGamesRootDirectory().Returns(Path.Combine(Path.GetTempPath(), "LostieLauncherTests-root"));
        _contentService.GetGameDirectory(Arg.Any<string>())
            .Returns(ci => Path.Combine(Path.GetTempPath(), "LostieLauncherTests-extract", ci.Arg<string>()!));
        var releaseDownload = new TaskCompletionSource<DownloadResult>();
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(_ => releaseDownload.Task);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Alpha", version: "1.0.0")
        ]));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;
        var activeCard = vm.Games.Single();

        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Failed());
        await vm.RefreshAsync();
        vm.IsContentStale.ShouldBeTrue();

        var releaseCatalogue = new TaskCompletionSource<CatalogueResult>();
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(_ => releaseCatalogue.Task);
        var silentRefresh = vm.RefreshAsync(showLoading: false);

        var downloadTask = vm.StartUpdateCommand.ExecuteAsync(new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip"));
        activeCard.DownloadStatus.ShouldBe(GameDownloadStatus.Downloading);
        _globalViewModel.IsDownloading.ShouldBeTrue();

        releaseCatalogue.SetResult(CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]));
        var refreshed = await silentRefresh;

        refreshed.ShouldBeFalse();
        ReferenceEquals(vm.Games.Single(), activeCard).ShouldBeTrue();
        vm.Games.Single().DownloadStatus.ShouldBe(GameDownloadStatus.Downloading);
        vm.IsContentStale.ShouldBeTrue();

        releaseDownload.SetResult(DownloadResult.Cancelled());
        await downloadTask;
    }

    [Fact]
    public async Task RefreshAsync_WithPausedDownload_PreservesPausedStatusProgressAndAllowsResume()
    {
        InitEnglishStrings();
        var calls = new List<(string Url, string Dest)>();
        var progressRecorded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirstDownload = new TaskCompletionSource<DownloadResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                calls.Add((ci.ArgAt<string>(0), ci.ArgAt<string>(1)));
                if (calls.Count == 1)
                {
                    ci.ArgAt<IProgress<DownloadProgressInfo>>(2).Report(new DownloadProgressInfo(Percent: 42, BytesPerSecond: 10, TotalBytes: 100, DownloadedBytes: 42));
                    return releaseFirstDownload.Task;
                }
                return Task.FromResult(DownloadResult.Cancelled());
            });
        _settingsService.GetGamesRootDirectory().Returns(Path.Combine(Path.GetTempPath(), "LostieLauncherTests-root"));
        _contentService.GetGameDirectory(Arg.Any<string>())
            .Returns(ci => Path.Combine(Path.GetTempPath(), "LostieLauncherTests-extract", ci.Arg<string>()!));
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(
            CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]),
            CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;
        var originalCard = vm.Games.Single();
        originalCard.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(GameInfo.DownloadProgressValue) && originalCard.DownloadProgressValue == 42)
                progressRecorded.TrySetResult();
        };
        var args = new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip");

        var firstDownload = vm.StartUpdateCommand.ExecuteAsync(args);
        await progressRecorded.Task.WaitAsync(TimeSpan.FromSeconds(5));
        releaseFirstDownload.SetResult(DownloadResult.Cancelled());
        await firstDownload;
        originalCard.DownloadStatus.ShouldBe(GameDownloadStatus.Paused);

        await vm.RefreshAsync();
        var refreshedCard = vm.Games.Single();
        ReferenceEquals(originalCard, refreshedCard).ShouldBeFalse();
        refreshedCard.DownloadStatus.ShouldBe(GameDownloadStatus.Paused);
        refreshedCard.DownloadProgressValue.ShouldBe(42);

        calls.Clear();
        await vm.StartDownloadCommand.ExecuteAsync(args);

        calls.ShouldHaveSingleItem();
        calls[0].Url.ShouldBe("https://download.test/a/alpha.zip");
    }

    [Fact]
    public async Task RefreshAsync_WithActiveDownload_PreservesDownloadingStateAndRoutesProgressToNewCard()
    {
        InitEnglishStrings();
        _settingsService.GetGamesRootDirectory().Returns(Path.Combine(Path.GetTempPath(), "LostieLauncherTests-root"));
        _contentService.GetGameDirectory(Arg.Any<string>())
            .Returns(ci => Path.Combine(Path.GetTempPath(), "LostieLauncherTests-extract", ci.Arg<string>()!));
        var releaseDownload = new TaskCompletionSource<DownloadResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        IProgress<DownloadProgressInfo>? capturedProgress = null;
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                capturedProgress = ci.ArgAt<IProgress<DownloadProgressInfo>>(2);
                return releaseDownload.Task;
            });
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(
            CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]),
            CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;
        var originalCard = vm.Games.Single();

        var downloadTask = vm.StartUpdateCommand.ExecuteAsync(new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip"));
        originalCard.DownloadStatus.ShouldBe(GameDownloadStatus.Downloading);

        await vm.RefreshAsync(showLoading: true);
        var refreshedCard = vm.Games.Single();
        ReferenceEquals(originalCard, refreshedCard).ShouldBeFalse();
        refreshedCard.DownloadStatus.ShouldBe(GameDownloadStatus.Downloading);

        var progressApplied = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        refreshedCard.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(GameInfo.DownloadProgressValue) && refreshedCard.DownloadProgressValue == 60)
                progressApplied.TrySetResult();
        };

        capturedProgress.ShouldNotBeNull();
        capturedProgress.Report(new DownloadProgressInfo(Percent: 60, BytesPerSecond: 2048, TotalBytes: 100, DownloadedBytes: 60));
        await progressApplied.Task.WaitAsync(TimeSpan.FromSeconds(5));

        refreshedCard.DownloadProgressValue.ShouldBe(60);

        releaseDownload.SetResult(DownloadResult.Cancelled());
        await downloadTask;
        refreshedCard.DownloadStatus.ShouldBe(GameDownloadStatus.Paused);
    }

    [Fact]
    public async Task SwitchToSpecialVersionAsync_WhenAnotherDownloadIsActive_ShowsBusyDialog()
    {
        var strings = InitEnglishStrings();
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([
            TestData.Game(name: "Alpha", version: "1.0.0")
        ]));
        var vm = CreateSut();
        await vm.LibraryLoadedTask;
        _globalViewModel.IsDownloading = true;

        await vm.SwitchToSpecialVersionAsync(new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip"), CancellationToken.None, confirmExecutableLock: true);

        _messageDialog.ReceivedCalls().ShouldHaveSingleItem();
        _messageDialog.Received(1).Show(strings.UpdateCheckBusyTitle,
            strings.SpecialVersionBusyMessage, MessageDialogIcon.Information);
        await _contentService.DidNotReceive().IsServerActionBlockedAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RefreshAsync_WithPausedSpecialVersionDownload_PreservesSpecialSessionOnResume()
    {
        InitEnglishStrings();
        var calls = new List<string>();
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                calls.Add(ci.ArgAt<string>(0));
                return Task.FromResult(DownloadResult.Cancelled());
            });
        _settingsService.GetGamesRootDirectory().Returns(Path.Combine(Path.GetTempPath(), "LostieLauncherTests-root"));
        _contentService.GetGameDirectory(Arg.Any<string>())
            .Returns(ci => Path.Combine(Path.GetTempPath(), "LostieLauncherTests-extract", ci.Arg<string>()!));
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(
            CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]),
            CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;
        var specialConfig = new SpecialVersionConfig
        {
            Archivo = "special.zip",
            Sha256 = new string('a', 64),
            Version = "1.0.0-beta",
            Tipo = "beta"
        };
        var specialArgs = new GameDownloadArgs("alpha", "1.0.0-beta", "/a/alpha.zip", "ABCD-1234-EFGH-5678-IJKL");
        const string specialUrl = "https://download.test/ABCD-1234-EFGH-5678-IJKL/special.zip";

        await vm.StartSessionAsync(vm.Games.Single(), specialArgs, specialUrl, specialConfig, isUpdate: true);
        vm.Games.Single().DownloadStatus.ShouldBe(GameDownloadStatus.Paused);

        await vm.RefreshAsync();
        vm.Games.Single().DownloadStatus.ShouldBe(GameDownloadStatus.Paused);

        calls.Clear();
        await vm.StartDownloadCommand.ExecuteAsync(new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip"));

        calls.ShouldHaveSingleItem();
        calls[0].ShouldBe(specialUrl);
    }

    [Fact]
    public async Task RefreshAsync_WithPausedDownloadRemovedFromCatalogue_DoesNotPurgeActiveSessionPartialFile()
    {
        InitEnglishStrings();
        using var root = new TempDirectoryFixture("downloads-purge-paused");
        var downloads = Directory.CreateDirectory(root.Combine(".downloads")).FullName;
        var args = new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip");
        var partPath = Path.Combine(downloads, DownloadPathUtils.GetZipFileName(args) + ".part");
        File.WriteAllText(partPath, "partial bytes");

        _settingsService.GetGamesRootDirectory().Returns(root.Path);
        _contentService.GetGameDirectory(Arg.Any<string>())
            .Returns(ci => root.Combine(ci.Arg<string>()!));
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(DownloadResult.Cancelled()));
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(
            CatalogueResult.Loaded([TestData.Game(name: "Alpha", version: "1.0.0")]),
            CatalogueResult.Loaded([TestData.Game(name: "Bravo", version: "1.0.0")]));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        await vm.StartUpdateCommand.ExecuteAsync(args);
        await vm.RefreshAsync();

        File.Exists(partPath).ShouldBeTrue();
    }

    [Fact]
    public async Task PauseAndResume_UpdatesGlobalHasPausedDownloadsFlag()
    {
        InitEnglishStrings();
        using var root = new TempDirectoryFixture("global-paused-flag");
        var extractDir = root.Combine("Alpha");
        var payload = TestData.ZipWithSingleEntry("Game.exe", "game-binary");
        var sha256 = Convert.ToHexString(SHA256.HashData(payload));
        var game = TestData.Game(name: "Alpha", version: "1.0.0", sha256: sha256);

        var attempts = 0;
        _settingsService.GetGamesRootDirectory().Returns(root.Path);
        _contentService.GetGameDirectory("Alpha").Returns(extractDir);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([game]));
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(async ci =>
            {
                attempts++;
                if (attempts == 1) return DownloadResult.Cancelled();
                var dest = ci.ArgAt<string>(1);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                await File.WriteAllBytesAsync(dest, payload);
                return DownloadResult.Succeeded();
            });

        var vm = CreateSut();
        await vm.LibraryLoadedTask;
        var args = new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip");

        _globalViewModel.HasPausedDownloads.ShouldBeFalse();
        _globalViewModel.HasActiveOrPausedDownloads.ShouldBeFalse();

        await vm.StartUpdateCommand.ExecuteAsync(args);

        _globalViewModel.IsDownloading.ShouldBeFalse();
        _globalViewModel.HasPausedDownloads.ShouldBeTrue();
        _globalViewModel.HasActiveOrPausedDownloads.ShouldBeTrue();

        await vm.StartDownloadCommand.ExecuteAsync(args);

        _globalViewModel.IsDownloading.ShouldBeFalse();
        _globalViewModel.HasPausedDownloads.ShouldBeFalse();
        _globalViewModel.HasActiveOrPausedDownloads.ShouldBeFalse();
    }

    [Fact]
    public async Task StartUpdateCommand_WhileGameIsRunning_RefusesAndShowsRunningDialog()
    {
        var strings = InitEnglishStrings();
        using var root = new TempDirectoryFixture("lib-update-running");
        var game = TestData.Game(name: "Alpha", version: "2.0.0");
        _settingsService.GetGamesRootDirectory().Returns(root.Path);
        _contentService.GetGameDirectory("Alpha").Returns(root.Combine("Alpha"));
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([game]));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        using var process = TestProcess.StartBlocking();
        _globalViewModel.TrackRunningGame("Alpha", process);

        try
        {
            await vm.StartUpdateCommand.ExecuteAsync(new GameDownloadArgs("alpha", "2.0.0", "/a/alpha.zip"));

            _messageDialog.ReceivedCalls().ShouldHaveSingleItem();
            _messageDialog.Received(1).Show(strings.UninstallGameRunningTitle,
                string.Format(strings.UpdateGameRunningMessage, "Alpha"), MessageDialogIcon.Error);
            await _downloadService.DidNotReceive().DownloadAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>());
        }
        finally
        {
            _globalViewModel.UntrackRunningGame("Alpha", process);
            process.Kill();
        }
    }

    [Fact]
    public async Task StartUpdateCommand_WhenExecutableIsLockedAndUserDeclines_DoesNotDownload()
    {
        var strings = InitEnglishStrings();
        using var root = new TempDirectoryFixture("lib-update-locked");
        var gameDir = root.Combine("Alpha");
        Directory.CreateDirectory(gameDir);
        var exePath = Path.Combine(gameDir, "Game.exe");
        File.WriteAllText(exePath, "binary");

        var game = TestData.Game(name: "Alpha", version: "2.0.0");
        _settingsService.GetGamesRootDirectory().Returns(root.Path);
        _contentService.GetGameDirectory("Alpha").Returns(gameDir);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([game]));

        _messageDialog.Confirm(strings.UninstallGameRunningTitle, string.Format(strings.UpdateMaybeRunningMessage, "Alpha"), MessageDialogIcon.Error)
            .Returns(false);
        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        using var handle = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.Read);

        await vm.StartUpdateCommand.ExecuteAsync(new GameDownloadArgs("alpha", "2.0.0", "/a/alpha.zip"));

        _messageDialog.ReceivedCalls().ShouldHaveSingleItem();
        _messageDialog.Received(1).Confirm(strings.UninstallGameRunningTitle, string.Format(strings.UpdateMaybeRunningMessage, "Alpha"), MessageDialogIcon.Error);
        await _downloadService.DidNotReceive().DownloadAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SwitchToSpecialVersionAsync_WhileGameIsRunning_RefusesBeforeKeyDialog()
    {
        var strings = InitEnglishStrings();
        using var root = new TempDirectoryFixture("lib-switch-running");
        var game = TestData.Game(name: "Alpha", version: "1.0.0");
        _contentService.GetGameDirectory("Alpha").Returns(root.Combine("Alpha"));
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([game]));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        using var process = TestProcess.StartBlocking();
        _globalViewModel.TrackRunningGame("Alpha", process);

        try
        {
            await vm.SwitchToSpecialVersionAsync(new GameDownloadArgs("alpha", "1.0.0", "/a/alpha.zip"), CancellationToken.None, confirmExecutableLock: true);

            _messageDialog.ReceivedCalls().ShouldHaveSingleItem();
            _messageDialog.Received(1).Show(strings.UninstallGameRunningTitle,
                string.Format(strings.SwitchSpecialVersionGameRunningMessage, "Alpha"), MessageDialogIcon.Error);
            await _downloadService.DidNotReceive().FetchSpecialVersionConfigAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        }
        finally
        {
            _globalViewModel.UntrackRunningGame("Alpha", process);
            process.Kill();
        }
    }

    [Fact]
    public async Task StartDownloadCommand_ResumingPausedUpdateWhileGameIsRunning_RefusesWithoutDownloading()
    {
        var strings = InitEnglishStrings();
        using var root = new TempDirectoryFixture("lib-resume-running");
        var game = TestData.Game(name: "Alpha", version: "2.0.0");
        _settingsService.GetGamesRootDirectory().Returns(root.Path);
        _contentService.GetGameDirectory("Alpha").Returns(root.Combine("Alpha"));
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([game]));
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(DownloadResult.Cancelled()));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        var args = new GameDownloadArgs("alpha", "2.0.0", "/a/alpha.zip");
        await vm.StartUpdateCommand.ExecuteAsync(args);
        vm.Games.Single().DownloadStatus.ShouldBe(GameDownloadStatus.Paused);

        using var process = TestProcess.StartBlocking();
        _globalViewModel.TrackRunningGame("Alpha", process);

        try
        {
            await vm.StartDownloadCommand.ExecuteAsync(args);

            _messageDialog.ReceivedCalls().ShouldHaveSingleItem();
            _messageDialog.Received(1).Show(strings.UninstallGameRunningTitle,
                string.Format(strings.UpdateGameRunningMessage, "Alpha"), MessageDialogIcon.Error);
            await _downloadService.Received(1).DownloadAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>());
        }
        finally
        {
            _globalViewModel.UntrackRunningGame("Alpha", process);
            process.Kill();
        }
    }

    [Fact]
    public async Task StartSessionAsync_WhenInstallSucceeds_WritesManifestWithGameMetadata()
    {
        InitEnglishStrings();
        using var root = new TempDirectoryFixture("lib-manifest-write");
        var zipBytes = TestData.ZipWithSingleEntry();
        var sha = Convert.ToHexStringLower(SHA256.HashData(zipBytes));
        var game = TestData.Game(name: "Alpha", version: "1.0.0", sha256: sha);
        var extractDir = root.Combine("Alpha");

        _settingsService.GetGamesRootDirectory().Returns(root.Path);
        _contentService.GetGameDirectory("Alpha").Returns(extractDir);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([game]));
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var dest = ci.ArgAt<string>(1);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.WriteAllBytes(dest, zipBytes);
                return Task.FromResult(DownloadResult.Succeeded());
            });

        InstalledGameManifest? written = null;
        _manifestStore.WriteAsync(Arg.Do<InstalledGameManifest>(m => written = m), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        await vm.StartSessionAsync(game, new GameDownloadArgs(game.GameId, game.Version, game.RutaRelativa), "https://download.test/a.zip", specialConfig: null, isUpdate: false);

        written.ShouldBe(new InstalledGameManifest("alpha", game.Id, "Alpha", "1.0.0", null));
        await _contentService.Received(1).RegisterGameAsync(game.Id, "Alpha", "1.0.0", null);
    }

    [Fact]
    public async Task StartSessionAsync_WhenManifestWriteFails_RollsBackFreshInstallWithoutRegistering()
    {
        var strings = InitEnglishStrings();
        using var root = new TempDirectoryFixture("lib-manifest-fail");
        var zipBytes = TestData.ZipWithSingleEntry();
        var sha = Convert.ToHexStringLower(SHA256.HashData(zipBytes));
        var game = TestData.Game(name: "Alpha", version: "1.0.0", sha256: sha);
        var extractDir = root.Combine("Alpha");

        _settingsService.GetGamesRootDirectory().Returns(root.Path);
        _contentService.GetGameDirectory("Alpha").Returns(extractDir);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([game]));
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var dest = ci.ArgAt<string>(1);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.WriteAllBytes(dest, zipBytes);
                return Task.FromResult(DownloadResult.Succeeded());
            });
        _manifestStore.WriteAsync(Arg.Any<InstalledGameManifest>(), Arg.Any<CancellationToken>())
            .Returns<Task>(_ => throw new IOException("Disk full"));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        await vm.StartSessionAsync(game, new GameDownloadArgs(game.GameId, game.Version, game.RutaRelativa), "https://download.test/a.zip", specialConfig: null, isUpdate: false);

        Directory.Exists(extractDir).ShouldBeFalse();
        await _contentService.DidNotReceive().RegisterGameAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>());
        _messageDialog.ReceivedCalls().ShouldHaveSingleItem();
        _messageDialog.Received(1).Show(strings.InstallationErrorTitle, strings.InstallationErrorMessage, MessageDialogIcon.Error);
    }

    [Fact]
    public async Task StartSessionAsync_WhenFreshRegistryWriteFails_RemovesWrittenManifest()
    {
        InitEnglishStrings();
        using var root = new TempDirectoryFixture("lib-registry-fail-manifest");
        var zipBytes = TestData.ZipWithSingleEntry();
        var sha = Convert.ToHexStringLower(SHA256.HashData(zipBytes));
        var game = TestData.Game(name: "Alpha", version: "1.0.0", sha256: sha);
        var extractDir = root.Combine("Alpha");

        _settingsService.GetGamesRootDirectory().Returns(root.Path);
        _contentService.GetGameDirectory("Alpha").Returns(extractDir);
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([game]));
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var dest = ci.ArgAt<string>(1);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.WriteAllBytes(dest, zipBytes);
                return Task.FromResult(DownloadResult.Succeeded());
            });
        _contentService.RegisterGameAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>())
            .Returns<Task>(_ => throw new IOException("Registry locked"));

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        await vm.StartSessionAsync(game, new GameDownloadArgs(game.GameId, game.Version, game.RutaRelativa), "https://download.test/a.zip", specialConfig: null, isUpdate: false);

        Directory.Exists(extractDir).ShouldBeFalse();
        await _manifestStore.Received(1).RemoveAsync("alpha", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartUpdateCommand_RequestsScrollToTargetGameAndClearsPendingTarget()
    {
        InitEnglishStrings();
        using var root = new TempDirectoryFixture("lib-update-scroll");
        var game = TestData.Game(name: "Alpha", version: "1.0.0");
        _settingsService.GetGamesRootDirectory().Returns(root.Path);
        _contentService.GetGameDirectory("Alpha").Returns(root.Combine("Alpha"));
        _contentService.GetGamesAsync(Arg.Any<bool>()).Returns(CatalogueResult.Loaded([game]));
        _downloadService
            .DownloadAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IProgress<DownloadProgressInfo>>(), Arg.Any<CancellationToken>())
            .Returns(DownloadResult.Cancelled());

        var vm = CreateSut();
        await vm.LibraryLoadedTask;

        string? scrolledTo = null;
        string? pendingDuringEvent = null;
        vm.ScrollToGameRequested += id =>
        {
            scrolledTo = id;
            pendingDuringEvent = vm.PendingScrollGameId;
        };

        await vm.StartUpdateCommand.ExecuteAsync(new GameDownloadArgs(game.GameId, game.Version, game.RutaRelativa));

        scrolledTo.ShouldBe("alpha");
        pendingDuringEvent.ShouldBe("alpha");
        vm.PendingScrollGameId.ShouldBeNull();
    }
}
