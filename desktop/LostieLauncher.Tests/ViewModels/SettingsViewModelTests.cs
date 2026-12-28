using Avalonia;
using Avalonia.Markup.Xaml.Styling;
using LostieLauncher.Content;
using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.ViewModels;

namespace LostieLauncher.Tests.ViewModels;

[Collection(AvaloniaCollection.Name)]
public class SettingsViewModelTests(AvaloniaApplicationFixture fixture)
{
    private readonly ISettingsService _settingsService = Substitute.For<ISettingsService>();
    private readonly IWindowsStartupService _startupService = Substitute.For<IWindowsStartupService>();
    private readonly GlobalViewModel _globalViewModel = new(new SynchronousUiDispatcher());
    private readonly IUpdateService _updateService = Substitute.For<IUpdateService>();
    private readonly IDownloadLocationService _downloadLocation = Substitute.For<IDownloadLocationService>();
    private readonly IDownloadLocationNotifier _downloadLocationNotifier = Substitute.For<IDownloadLocationNotifier>();
    private readonly IMessageDialog _messageDialog = Substitute.For<IMessageDialog>();
    private readonly IFolderPicker _folderPicker = Substitute.For<IFolderPicker>();

    private SettingsViewModel CreateSut(AppSettings? initial = null, bool startupEnabled = false)
    {
        var settings = initial ?? new AppSettings();
        _settingsService.Load().Returns(settings);
        _startupService.IsEnabled().Returns(startupEnabled);
        _startupService.Enable().Returns(true);
        _startupService.Disable().Returns(true);
        return new SettingsViewModel(_settingsService, _startupService, _globalViewModel, _updateService,
            _downloadLocation, _downloadLocationNotifier, _messageDialog, _folderPicker);
    }

    [Fact]
    public Task Constructor_LoadsValuesFromSettingsService() => fixture.Dispatch(() =>
    {
        var stored = new AppSettings
        {
            Language = AppLanguage.Eng,
            Theme = AppTheme.Empoleon,
            StartMinimized = true,
            AutoUpdate = true,
            DownloadDirectory = @"C:\games"
        };

        var vm = CreateSut(stored, startupEnabled: true);

        vm.Language.ShouldBe(AppLanguage.Eng);
        vm.Theme.ShouldBe(AppTheme.Empoleon);
        vm.StartMinimized.ShouldBeTrue();
        vm.AutoUpdate.ShouldBeTrue();
        vm.DownloadDirectory.ShouldBe(@"C:\games");
        vm.StartWithWindows.ShouldBeTrue();
    });

    [Fact]
    public void Constructor_EnsuresGamesRootDirectoryExists()
    {
        _ = CreateSut();

        _settingsService.Received(1).EnsureGamesRootDirectoryExists();
    }

    [Fact]
    public void Constructor_DoesNotPersistDuringInitialLoad()
    {
        _ = CreateSut(new AppSettings { Language = AppLanguage.Cat });

        _settingsService.DidNotReceive().Save(Arg.Any<AppSettings>());
    }

    [Fact]
    public void Constructor_AssignsItselfToInstanceSingleton()
    {
        var vm = CreateSut();

        SettingsViewModel.Instance.ShouldBeSameAs(vm);
    }

    [Fact]
    public void ResolveInstance_BeforeConstruction_ThrowsDiagnosticInsteadOfReturningNull()
    {
        var ex = Should.Throw<InvalidOperationException>(() => SettingsViewModel.ResolveInstance(null));
        ex.Message.ShouldContain(nameof(SettingsViewModel.Instance));
    }

    [Fact]
    public void ResolveInstance_AfterConstruction_ReturnsTheSameInstance()
    {
        var vm = CreateSut();

        SettingsViewModel.ResolveInstance(vm).ShouldBeSameAs(vm);
    }

    [Theory]
    [InlineData(AppLanguage.Eng, typeof(Eng))]
    [InlineData(AppLanguage.Cat, typeof(Cat))]
    [InlineData(AppLanguage.Eus, typeof(Eus))]
    [InlineData(AppLanguage.Gal, typeof(Gal))]
    [InlineData(AppLanguage.Por, typeof(Por))]
    [InlineData(AppLanguage.Val, typeof(Val))]
    [InlineData(AppLanguage.Fra, typeof(Fra))]
    [InlineData(AppLanguage.Esp, typeof(Esp))]
    public void Language_WhenChanged_ReplacesStringsWithMatchingResource(AppLanguage lang, Type expectedStringsType)
    {
        var vm = CreateSut();

        vm.Language = lang;

        vm.Strings.ShouldBeOfType(expectedStringsType);
    }

    [Fact]
    public Task Theme_WhenTheNewThemeCannotBeLoaded_RevertsToTheDefaultTheme() => fixture.Dispatch(() =>
    {
        var vm = CreateSut(new AppSettings { Theme = AppTheme.Empoleon });

        vm.Theme = (AppTheme)999;

        var themes = Application.Current!.Resources.MergedDictionaries.OfType<ResourceInclude>()
            .Where(d => d.Source?.OriginalString.Contains("Themes/") == true)
            .ToList();
        themes.ShouldHaveSingleItem().Source.ShouldBe(new Uri($"avares://LostieLauncher/Themes/{AppSettings.DefaultTheme}.axaml"));
        Application.Current.Resources.TryGetResource("PrimaryBgColor", null, out _).ShouldBeTrue();
    });

    [Fact]
    public void Language_WhenChanged_PersistsSettings()
    {
        var vm = CreateSut();
        _settingsService.ClearReceivedCalls();

        vm.Language = AppLanguage.Eng;

        _settingsService.Received(1).Save(Arg.Is<AppSettings>(s => s.Language == AppLanguage.Eng));
    }

    [Fact]
    public void Language_WhenChanged_RaisesPropertyChangedForBothLanguageAndStrings()
    {
        var vm = CreateSut();
        using var recorder = new PropertyChangedRecorder(vm);

        vm.Language = AppLanguage.Eng;

        recorder.WasRaised(nameof(SettingsViewModel.Language)).ShouldBeTrue();
        recorder.WasRaised(nameof(SettingsViewModel.Strings)).ShouldBeTrue();
    }

    [Fact]
    public void StartWithWindows_WhenSetToTrueAfterLoad_EnablesStartupService()
    {
        var vm = CreateSut(startupEnabled: false);

        vm.StartWithWindows = true;

        _startupService.Received(1).Enable();
    }

    [Fact]
    public void StartWithWindows_WhenSetToFalseAfterLoad_DisablesStartupService()
    {
        var vm = CreateSut(startupEnabled: true);

        vm.StartWithWindows = false;

        _startupService.Received(1).Disable();
    }

    [Fact]
    public void StartWithWindows_WhenEnableFails_RevertsToggleToRealState()
    {
        var vm = CreateSut(startupEnabled: false);
        _startupService.Enable().Returns(false);
        _startupService.IsEnabled().Returns(false);

        vm.StartWithWindows = true;

        _startupService.Received(1).Enable();
        vm.StartWithWindows.ShouldBeFalse();
    }

    [Fact]
    public void StartWithWindows_WhenDisableFails_RevertsToggleToRealState()
    {
        var vm = CreateSut(startupEnabled: true);
        _startupService.Disable().Returns(false);
        _startupService.IsEnabled().Returns(true);

        vm.StartWithWindows = false;

        _startupService.Received(1).Disable();
        vm.StartWithWindows.ShouldBeTrue();
    }

    [Fact]
    public void StartWithWindows_WhenEnableSucceeds_KeepsToggleOnAndPersists()
    {
        var vm = CreateSut(startupEnabled: false);
        _startupService.Enable().Returns(true);
        _settingsService.ClearReceivedCalls();

        vm.StartWithWindows = true;

        vm.StartWithWindows.ShouldBeTrue();
        _settingsService.Received(1).Save(Arg.Any<AppSettings>());
    }

    [Fact]
    public void StartWithWindows_DuringInitialLoad_DoesNotInvokeStartupService()
    {
        _ = CreateSut(startupEnabled: true);

        _startupService.DidNotReceive().Enable();
        _startupService.DidNotReceive().Disable();
    }

    [Fact]
    public void StartMinimized_WhenChanged_PersistsSettings()
    {
        var vm = CreateSut();
        _settingsService.ClearReceivedCalls();

        vm.StartMinimized = true;

        _settingsService.Received(1).Save(Arg.Is<AppSettings>(s => s.StartMinimized));
    }

    [Fact]
    public void AutoUpdate_WhenChanged_PersistsSettings()
    {
        var vm = CreateSut();
        _settingsService.ClearReceivedCalls();

        vm.AutoUpdate = true;

        _settingsService.Received(1).Save(Arg.Is<AppSettings>(s => s.AutoUpdate));
    }

    [Fact]
    public void DownloadDirectory_WhenChanged_PersistsAndEnsuresDirectoryExists()
    {
        var vm = CreateSut();
        _settingsService.ClearReceivedCalls();

        vm.DownloadDirectory = @"D:\NewFolder";

        _settingsService.Received(1).Save(Arg.Is<AppSettings>(s => s.DownloadDirectory == @"D:\NewFolder"));
        _settingsService.Received(1).EnsureGamesRootDirectoryExists();
    }

    [Fact]
    public void Constructor_PublishesTheGamesRootDirectory()
    {
        _settingsService.GetGamesRootDirectory().Returns(@"D:\Games\LostieLauncher");

        var vm = CreateSut(new AppSettings { DownloadDirectory = @"D:\Games" });

        vm.GamesRootDirectory.ShouldBe(@"D:\Games\LostieLauncher");
    }

    [Fact]
    public void DownloadDirectory_WhenChanged_RepublishesTheGamesRoot()
    {
        _settingsService.GetGamesRootDirectory().Returns(@"C:\Old\LostieLauncher");
        var vm = CreateSut();
        _settingsService.GetGamesRootDirectory().Returns(@"D:\New\LostieLauncher");

        vm.DownloadDirectory = @"D:\New";

        vm.GamesRootDirectory.ShouldBe(@"D:\New\LostieLauncher");
    }

    [Fact]
    public void Constructor_WhenTheStoredLibrarySitsUnderOneDrive_RaisesTheWarningFlag()
    {
        var root = @"C:\Users\someone\OneDrive\Documentos\LostieLauncher";
        _settingsService.GetGamesRootDirectory().Returns(root);
        _downloadLocation.IsOneDriveSynced(root).Returns(true);

        var vm = CreateSut(new AppSettings { DownloadDirectory = @"C:\Users\someone\OneDrive\Documentos" });

        vm.IsDownloadDirectoryOneDriveSynced.ShouldBeTrue();
        vm.DownloadDirectory.ShouldBe(@"C:\Users\someone\OneDrive\Documentos");
        _settingsService.DidNotReceive().Save(Arg.Any<AppSettings>());
    }

    [Fact]
    public void Constructor_WhenTheStoredLibraryIsNotSynced_LeavesTheWarningFlagDown()
    {
        _settingsService.GetGamesRootDirectory().Returns(@"C:\Users\someone\AppData\Local\LostieLauncher");
        _downloadLocation.IsOneDriveSynced(Arg.Any<string>()).Returns(false);

        var vm = CreateSut();

        vm.IsDownloadDirectoryOneDriveSynced.ShouldBeFalse();
    }

    [Fact]
    public void MarkWelcomeSeen_PersistsHasSeenWelcomeAsTrue()
    {
        var vm = CreateSut(new AppSettings { HasSeenWelcome = false });
        _settingsService.ClearReceivedCalls();

        vm.MarkWelcomeSeen();

        vm.HasSeenWelcome.ShouldBeTrue();
        _settingsService.Received(1).Save(Arg.Is<AppSettings>(s => s.HasSeenWelcome));
    }

    [Fact]
    public void MarkWelcomeSeen_RaisesPropertyChangedAndIgnoresRepeatCalls()
    {
        var vm = CreateSut(new AppSettings { HasSeenWelcome = false });
        _settingsService.ClearReceivedCalls();
        using var recorder = new PropertyChangedRecorder(vm);

        vm.MarkWelcomeSeen();
        vm.MarkWelcomeSeen();

        recorder.WasRaised(nameof(SettingsViewModel.HasSeenWelcome)).ShouldBeTrue();
        _settingsService.Received(1).Save(Arg.Is<AppSettings>(s => s.HasSeenWelcome));
    }

    [Fact]
    public void HasSeenWelcome_WhenInitialSettingsHadFlagSet_ReflectsStoredValue()
    {
        var vm = CreateSut(new AppSettings { HasSeenWelcome = true });

        var seen = vm.HasSeenWelcome;

        seen.ShouldBeTrue();
    }

    [Fact]
    public void BrowseDownloadDirectory_WhenDownloadInProgress_NotifiesUserAndDoesNotChangeDirectory()
    {
        var vm = CreateSut(new AppSettings { DownloadDirectory = @"C:\games" });
        _settingsService.ClearReceivedCalls();
        _globalViewModel.IsDownloading = true;

        vm.BrowseDownloadDirectoryCommand.Execute(null);

        _downloadLocationNotifier.Received(1).NotifyDownloadInProgress();
        vm.DownloadDirectory.ShouldBe(@"C:\games");
        _settingsService.DidNotReceive().Save(Arg.Any<AppSettings>());
    }

    [Fact]
    public void BrowseDownloadDirectory_WhenDownloadIsPaused_NotifiesUserAndDoesNotChangeDirectory()
    {
        var vm = CreateSut(new AppSettings { DownloadDirectory = @"C:\games" });
        _settingsService.ClearReceivedCalls();
        _globalViewModel.HasPausedDownloads = true;

        vm.BrowseDownloadDirectoryCommand.Execute(null);

        _downloadLocationNotifier.Received(1).NotifyDownloadInProgress();
        vm.DownloadDirectory.ShouldBe(@"C:\games");
        _settingsService.DidNotReceive().Save(Arg.Any<AppSettings>());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public void BrowseDownloadDirectory_WhenConfirmationIsDeclined_DoesNotOpenPicker(bool? confirmation)
    {
        var vm = CreateSut(new AppSettings { DownloadDirectory = @"C:\games" });
        _messageDialog.Confirm(vm.Strings.ChangeDownloadDirTitle, vm.Strings.ChangeDownloadDirMessage, MessageDialogIcon.Information)
            .Returns(confirmation);

        vm.BrowseDownloadDirectoryCommand.Execute(null);

        _messageDialog.Received(1).Confirm(vm.Strings.ChangeDownloadDirTitle, vm.Strings.ChangeDownloadDirMessage, MessageDialogIcon.Information);
        _folderPicker.DidNotReceive().PickFolder(Arg.Any<string?>());
        _settingsService.DidNotReceive().Save(Arg.Any<AppSettings>());
    }

    [Fact]
    public void BrowseDownloadDirectory_WhenPickerIsCancelled_DoesNotProbeOrSave()
    {
        var vm = CreateSut(new AppSettings { DownloadDirectory = @"C:\games" });
        _messageDialog.Confirm(vm.Strings.ChangeDownloadDirTitle, vm.Strings.ChangeDownloadDirMessage, MessageDialogIcon.Information)
            .Returns(true);
        _folderPicker.PickFolder(@"C:\games").Returns((string?)null);

        vm.BrowseDownloadDirectoryCommand.Execute(null);

        _folderPicker.Received(1).PickFolder(@"C:\games");
        _downloadLocation.DidNotReceive().Probe(Arg.Any<string>());
        _settingsService.DidNotReceive().Save(Arg.Any<AppSettings>());
    }

    [Fact]
    public void BrowseDownloadDirectory_WhenPickedFolderIsUsable_SavesNewDirectory()
    {
        var vm = CreateSut(new AppSettings { DownloadDirectory = @"C:\games" });
        const string picked = @"C:\new-games";
        _messageDialog.Confirm(vm.Strings.ChangeDownloadDirTitle, vm.Strings.ChangeDownloadDirMessage, MessageDialogIcon.Information)
            .Returns(true);
        _folderPicker.PickFolder(@"C:\games").Returns(picked);
        _downloadLocation.Probe(picked).Returns(DirectoryProbeResult.Usable(picked));

        vm.BrowseDownloadDirectoryCommand.Execute(null);

        vm.DownloadDirectory.ShouldBe(picked);
        _settingsService.Received(1).Save(Arg.Is<AppSettings>(settings => settings.DownloadDirectory == picked));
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
    public void BusyActionStrings_InEveryLanguage_AreNonEmptyAndDistinct(Type stringsType)
    {
        var strings = (IStrings)Activator.CreateInstance(stringsType)!;

        strings.ChangeDownloadDirBusyMessage.ShouldNotBeNullOrWhiteSpace();
        strings.SpecialVersionBusyMessage.ShouldNotBeNullOrWhiteSpace();
        strings.ChangeDownloadDirBusyMessage.ShouldNotBe(strings.UpdateCheckBusyMessage);
        strings.SpecialVersionBusyMessage.ShouldNotBe(strings.UpdateCheckBusyMessage);
        strings.ChangeDownloadDirBusyMessage.ShouldNotBe(strings.SpecialVersionBusyMessage);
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
    public void RunningGameUpdateStrings_InEveryLanguage_AreNonEmptyFormattedAndDistinct(Type stringsType)
    {
        var strings = (IStrings)Activator.CreateInstance(stringsType)!;

        strings.UpdateGameRunningMessage.ShouldNotBeNullOrWhiteSpace();
        strings.UpdateMaybeRunningMessage.ShouldNotBeNullOrWhiteSpace();
        strings.SwitchSpecialVersionGameRunningMessage.ShouldNotBeNullOrWhiteSpace();
        strings.SwitchSpecialVersionMaybeRunningMessage.ShouldNotBeNullOrWhiteSpace();

        strings.UpdateGameRunningMessage.ShouldContain("{0}");
        strings.UpdateMaybeRunningMessage.ShouldContain("{0}");
        strings.SwitchSpecialVersionGameRunningMessage.ShouldContain("{0}");
        strings.SwitchSpecialVersionMaybeRunningMessage.ShouldContain("{0}");

        strings.UpdateGameRunningMessage.ShouldNotBe(strings.UninstallGameRunningMessage);
        strings.SwitchSpecialVersionGameRunningMessage.ShouldNotBe(strings.UninstallGameRunningMessage);
        strings.UpdateGameRunningMessage.ShouldNotBe(strings.SwitchSpecialVersionGameRunningMessage);
        strings.UpdateMaybeRunningMessage.ShouldNotBe(strings.UninstallMaybeRunningMessage);
        strings.SwitchSpecialVersionMaybeRunningMessage.ShouldNotBe(strings.UninstallMaybeRunningMessage);
        strings.UpdateMaybeRunningMessage.ShouldNotBe(strings.SwitchSpecialVersionMaybeRunningMessage);
    }

    [Fact]
    public async Task CheckForUpdates_WhenDownloadInProgress_NotifiesUserAndDoesNotCheck()
    {
        var vm = CreateSut();
        _globalViewModel.IsDownloading = true;

        await vm.CheckForUpdatesCommand.ExecuteAsync(null);

        _updateService.Received(1).NotifyDownloadInProgress();
        await _updateService.DidNotReceive().CheckForUpdatesAsync(Arg.Any<bool>());
    }

    [Fact]
    public async Task CheckForUpdates_WhenNotDownloading_DelegatesToUpdateServiceNotifyingWhenUpToDate()
    {
        var vm = CreateSut();
        _globalViewModel.IsDownloading = false;

        await vm.CheckForUpdatesCommand.ExecuteAsync(null);

        await _updateService.Received(1).CheckForUpdatesAsync(true);
        _updateService.DidNotReceive().NotifyDownloadInProgress();
    }

    [Fact]
    public async Task CheckForUpdates_WhileAnotherCheckRuns_DoesNotStartASecondOne()
    {
        var vm = CreateSut();
        var check = new TaskCompletionSource();
        _updateService.CheckForUpdatesAsync(true).Returns(check.Task);

        var executions = Enumerable.Range(0, 3).Select(_ => vm.CheckForUpdatesCommand.ExecuteAsync(null)).ToList();
        await _updateService.Received(1).CheckForUpdatesAsync(true);
        check.SetResult();
        await Task.WhenAll(executions);
        await vm.CheckForUpdatesCommand.ExecuteAsync(null);

        await _updateService.Received(2).CheckForUpdatesAsync(true);
    }

    [Fact]
    public async Task CheckForUpdates_WhenTheCheckFails_AllowsAnotherOne()
    {
        var vm = CreateSut();
        _updateService.CheckForUpdatesAsync(true).Returns(Task.FromException(new InvalidOperationException("boom")), Task.CompletedTask);

        await Should.ThrowAsync<InvalidOperationException>(() => vm.CheckForUpdatesCommand.ExecuteAsync(null));
        await vm.CheckForUpdatesCommand.ExecuteAsync(null);

        await _updateService.Received(2).CheckForUpdatesAsync(true);
    }

    [Theory]
    [InlineData("0.9.3", "v0.9.3")]
    [InlineData("0.9.3-pre.2", "v0.9.3-pre.2")]
    public void FormatVersion_PackedVersion_PrefixesV(string version, string expected)
    {
        var formatted = SettingsViewModel.FormatVersion(version);

        formatted.ShouldBe(expected);
    }

    [Fact]
    public void FormatVersion_NullVersion_ReturnsUnknownFallback()
    {
        var formatted = SettingsViewModel.FormatVersion(null);

        formatted.ShouldBe("Unknown");
    }

    [Fact]
    public void CurrentVersion_BuiltAssembly_HasNoCommitHash()
    {
        var current = SettingsViewModel.CurrentVersion;

        current.ShouldMatch(@"^v\d+\.\d+\.\d+(-pre\.\d+)?$");
    }

    [Fact]
    public Task Constructor_WhenTheDownloadDriveIsMissing_KeepsTheStoredSettings() => fixture.Dispatch(() =>
    {
        _settingsService.GetGamesRootDirectory().Returns(@"Q:\Juegos\LostieLauncher");
        _settingsService.When(s => s.EnsureGamesRootDirectoryExists()).Do(_ => throw new DirectoryNotFoundException());

        var vm = CreateSut(new AppSettings { DownloadDirectory = @"Q:\Juegos", HasSeenWelcome = true });

        vm.HasSeenWelcome.ShouldBeTrue();
        vm.DownloadDirectory.ShouldBe(@"Q:\Juegos");
        vm.GamesRootDirectory.ShouldBe(@"Q:\Juegos\LostieLauncher");
        _settingsService.DidNotReceive().Save(Arg.Any<AppSettings>());
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task SavedSettings_AfterEveryChangeWithoutTheDownloadDrive_KeepTheDirectoryAndTheWelcomeFlag(bool hasSeenWelcome) => fixture.Dispatch(() =>
    {
        using var temp = new TempDirectoryFixture("settings-missing-drive");
        var unavailableDrive = temp.Combine("drive");
        File.WriteAllText(unavailableDrive, string.Empty);
        var stored = Path.Combine(unavailableDrive, "Juegos");
        File.WriteAllText(temp.Combine("launcher_settings.json"),
            System.Text.Json.JsonSerializer.Serialize(new AppSettings { DownloadDirectory = stored, HasSeenWelcome = hasSeenWelcome }));

        using (var service = new SettingsService(temp.Path, temp.Combine("legacy.json"), TimeSpan.FromMinutes(1)))
        {
            var vm = TestData.SettingsViewModel(settingsService: service);
            vm.HasSeenWelcome.ShouldBe(hasSeenWelcome);
            vm.Language = AppLanguage.Eng;
            vm.Theme = AppTheme.Empoleon;
            vm.StartMinimized = true;
            vm.MarkWelcomeSeen();
            vm.Theme = AppSettings.DefaultTheme;
        }

        using var restarted = new SettingsService(temp.Path, temp.Combine("legacy.json"), TimeSpan.FromMinutes(1));
        var saved = restarted.Load();
        saved.Language.ShouldBe(AppLanguage.Eng);
        saved.DownloadDirectory.ShouldBe(stored);
        saved.HasSeenWelcome.ShouldBeTrue();
        File.Delete(unavailableDrive);
        TestData.SettingsViewModel(settingsService: restarted).GamesRootDirectory.ShouldBe(Path.Combine(stored, "LostieLauncher"));
        Directory.Exists(Path.Combine(stored, "LostieLauncher")).ShouldBeTrue();
    });
}
