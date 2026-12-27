using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LostieLauncher.Models;
using LostieLauncher.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;

namespace LostieLauncher.ViewModels;

public partial class GamesViewModel : ObservableObject, ILoadingViewModel, IDisposable
{
    private readonly IContentService _contentService;
    private readonly LibraryViewModel _libraryViewModel;
    private readonly GlobalViewModel _globalViewModel;
    private readonly IInstalledGameManifestStore _manifestStore;
    private readonly INetworkCostService _networkCostService;
    private readonly IMessageDialog _messageDialog;
    private readonly IUiDispatcher _uiDispatcher;
    private readonly IMainWindowState _mainWindowState;
    private readonly Func<string, Process?>? _launchProcess;

    private readonly Dictionary<InstalledGameInfo, (GameInfo Remote, PropertyChangedEventHandler Handler)> _remoteSubscriptions = [];

    private const string HelpFolderName = "ayuda";
    private static readonly TimeSpan DefaultUninstallDeparture = GameCardTakeoverPolicy.EjectLoop + GameCardTakeoverPolicy.TakeoverFade;
    private readonly TimeSpan _uninstallDeparture;
    private readonly SemaphoreSlim _loadGate = new(1, 1);
    private int _localChanges;
    private bool _disposed;

    public event Action? NavigateToLibraryRequested;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(IsListVisible))]
    public partial ObservableCollection<InstalledGameInfo> InstalledGames { get; set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(IsListVisible))]
    public partial bool IsLoading { get; set; }

    public bool IsEmpty => !IsLoading && InstalledGames.Count == 0;
    public bool IsListVisible => !IsLoading && InstalledGames.Count > 0;
    internal Task InitialLoadTask { get; }

    public GamesViewModel(
        IContentService contentService,
        LibraryViewModel libraryViewModel,
        GlobalViewModel globalViewModel,
        IInstalledGameManifestStore manifestStore,
        INetworkCostService networkCostService,
        IMessageDialog messageDialog,
        IUiDispatcher uiDispatcher,
        IMainWindowState mainWindowState)
        : this(contentService, libraryViewModel, globalViewModel, manifestStore, networkCostService, messageDialog, uiDispatcher, mainWindowState, DefaultUninstallDeparture)
    {
    }

    internal GamesViewModel(
        IContentService contentService,
        LibraryViewModel libraryViewModel,
        GlobalViewModel globalViewModel,
        IInstalledGameManifestStore manifestStore,
        INetworkCostService networkCostService,
        IMessageDialog messageDialog,
        IUiDispatcher uiDispatcher,
        IMainWindowState mainWindowState,
        TimeSpan uninstallDeparture,
        Func<string, Process?>? launchProcess = null)
    {
        ArgumentNullException.ThrowIfNull(messageDialog);
        ArgumentNullException.ThrowIfNull(uiDispatcher);
        ArgumentNullException.ThrowIfNull(mainWindowState);

        _contentService = contentService;
        _libraryViewModel = libraryViewModel;
        _globalViewModel = globalViewModel;
        _manifestStore = manifestStore;
        _networkCostService = networkCostService;
        _uninstallDeparture = uninstallDeparture;
        _messageDialog = messageDialog;
        _uiDispatcher = uiDispatcher;
        _mainWindowState = mainWindowState;
        _launchProcess = launchProcess;
        _libraryViewModel.GameInstalled += OnGameInstalled;
        _libraryViewModel.PropertyChanged += OnLibraryPropertyChanged;
        InitialLoadTask = LoadAndAutoUpdateAsync();
    }

    public Task RefreshAsync() => LoadInstalledGamesAsync();

    public Task ReloadFromNewDirectoryAsync()
    {
        _localChanges++;
        IsLoading = true;
        DetachAllRemoteSubscriptions();
        InstalledGames = [];
        return LoadInstalledGamesAsync();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _libraryViewModel.GameInstalled -= OnGameInstalled;
        _libraryViewModel.PropertyChanged -= OnLibraryPropertyChanged;
        DetachAllRemoteSubscriptions();
        GC.SuppressFinalize(this);
    }

    private void OnLibraryPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(LibraryViewModel.Games)) return;

        foreach (var installed in InstalledGames) LinkToCatalogue(installed);
    }

    private async void OnGameInstalled(string gameName, string version, string? tipo)
    {
        try
        {
            var playtimes = await _contentService.GetAllPlaytimesAsync().ConfigureAwait(false);

            var updated = _uiDispatcher.TryInvoke(() =>
            {
                var remote = FindLibraryGame(gameName);
                var local = new LocalGameInfo { Id = remote?.Id ?? Guid.Empty, Nombre = gameName, Version = version, Tipo = tipo };
                var info = BuildInstalledGameInfo(local, playtimes);

                var existing = FindInstalledGame(gameName);
                if (existing != null)
                {
                    DetachRemoteSubscription(existing);
                    InstalledGames.Remove(existing);
                }

                AttachRemoteProgress(info, remote);
                InstalledGames.Add(info);
                OnLocalGamesChanged();
            });

            if (!updated) return;

            Logs.DebugLogManager($"Games list updated after install: {gameName} {VersionUtils.FormatDisplayVersion(version)}{(tipo is not null ? $" ({tipo})" : "")}.");
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }
    }

    private async Task LoadInstalledGamesAsync()
    {
        await _loadGate.WaitAsync();
        IsLoading = InstalledGames.Count == 0;

        try
        {
            int changes;
            List<LocalGameInfo> localGames;
            Dictionary<Guid, int> playtimes;

            do
            {
                changes = _localChanges;
                localGames = await _contentService.GetLocalGamesAsync();
                playtimes = await _contentService.GetAllPlaytimesAsync();
            } while (changes != _localChanges);

            ShowInstalledGames(localGames, playtimes);
            Logs.DebugLogManager($"Installed games loaded: {InstalledGames.Count} games.");
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }
        finally
        {
            IsLoading = false;
            _loadGate.Release();
        }
    }

    private void ShowInstalledGames(List<LocalGameInfo> localGames, IReadOnlyDictionary<Guid, int> playtimes)
    {
        List<InstalledGameInfo> installed = [.. localGames.Select(local => ReuseOrBuildInstalledGameInfo(local, playtimes))];

        DetachAllRemoteSubscriptions();
        foreach (var info in installed) LinkToCatalogue(info);

        if (!installed.SequenceEqual(InstalledGames)) InstalledGames = new ObservableCollection<InstalledGameInfo>(installed);
    }

    private InstalledGameInfo ReuseOrBuildInstalledGameInfo(LocalGameInfo local, IReadOnlyDictionary<Guid, int> playtimes)
    {
        var info = BuildInstalledGameInfo(local, playtimes);
        var shown = FindInstalledGame(local.Nombre);
        if (shown is null || (shown.Id, shown.InstalledVersion, shown.Tipo) != (info.Id, info.InstalledVersion, info.Tipo)) return info;

        shown.PlaytimeMinutes = info.PlaytimeMinutes;
        shown.HasHelpFolder = info.HasHelpFolder;
        return shown;
    }

    private void OnLocalGamesChanged()
    {
        _localChanges++;
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(IsListVisible));
    }

    private async Task LoadAndAutoUpdateAsync()
    {
        await LoadInstalledGamesAsync();
        await _libraryViewModel.LibraryLoadedTask;

        if (!SettingsViewModel.Instance.AutoUpdate) return;
        foreach (var game in InstalledGames.Where(g => g.HasUpdate && !g.IsSpecialVersion).ToList())
        {
            if (!InstalledGames.Contains(game) || game.IsUninstalling) continue;

            var cost = _networkCostService.GetInternetConnectionCost();
            if (cost != NetworkCost.Unmetered)
            {
                Logs.InfoLogManager($"Automatic game updates skipped at startup: internet connection cost is {cost}.");
                break;
            }

            await UpdateCoreAsync(game, navigateToLibrary: false);
        }
    }

    [RelayCommand]
    private Task UpdateAsync(string gameName)
    {
        var installedGame = FindInstalledGame(gameName);
        return installedGame is null ? Task.CompletedTask : UpdateCoreAsync(installedGame, navigateToLibrary: true);
    }

    internal InstalledGameInfo BuildInstalledGameInfo(LocalGameInfo local, IReadOnlyDictionary<Guid, int> playtimes)
    {
        var info = new InstalledGameInfo
        {
            Id = local.Id,
            Nombre = local.Nombre,
            InstalledVersion = local.Version,
            Tipo = local.Tipo,
            PlaytimeMinutes = local.Id != Guid.Empty && playtimes.TryGetValue(local.Id, out var pt) ? pt : 0,
            HasHelpFolder = SafeHasHelpFolder(local.Nombre)
        };
        SyncCatalogueData(info, FindLibraryGame(info.Nombre, info.Id));
        return info;
    }

    private static void SyncCatalogueData(InstalledGameInfo installed, GameInfo? remote)
    {
        var hasUpdate = remote is not null && VersionUtils.IsNewerVersion(remote.Version, installed.InstalledVersion);
        installed.HasUpdate = hasUpdate;
        installed.UpdateVersion = hasUpdate && remote is not null ? remote.Version : string.Empty;
        installed.Logo = remote?.Logo ?? string.Empty;
        installed.IsInCatalogue = remote is not null;
    }

    private void LinkToCatalogue(InstalledGameInfo installed)
    {
        var remote = FindLibraryGame(installed.Nombre, installed.Id);
        SyncCatalogueData(installed, remote);
        AttachRemoteProgress(installed, remote);
    }

    private GameInfo? FindLibraryGame(string gameName, Guid id = default) =>
        _libraryViewModel.Games.FirstOrDefault(r => (id != Guid.Empty && r.Id == id) || string.Equals(r.Nombre, gameName, StringComparison.OrdinalIgnoreCase));

    private InstalledGameInfo? FindInstalledGame(string gameName) =>
        InstalledGames.FirstOrDefault(g => string.Equals(g.Nombre, gameName, StringComparison.OrdinalIgnoreCase));

    private static GameDownloadArgs CreateDownloadArgs(GameInfo game) => new(game.GameId, game.Version, game.RutaRelativa);

    private static bool IsActiveTransferStatus(GameDownloadStatus status) =>
        status is GameDownloadStatus.Downloading or GameDownloadStatus.Paused or GameDownloadStatus.VerifyingIntegrity or GameDownloadStatus.Extracting;

    private static void SyncDownloadState(InstalledGameInfo installed, GameInfo remote)
    {
        installed.DownloadStatus = remote.DownloadStatus;
        installed.DownloadProgressValue = remote.DownloadProgressValue;
        installed.DownloadSpeedText = remote.DownloadSpeedText;
        installed.DownloadRemainingText = remote.DownloadRemainingText;
        installed.IsUpdating = IsActiveTransferStatus(remote.DownloadStatus);
    }

    private void AttachRemoteProgress(InstalledGameInfo installed, GameInfo? remote)
    {
        DetachRemoteSubscription(installed);

        if (remote is null)
        {
            installed.DownloadStatus = GameDownloadStatus.Downloaded;
            installed.DownloadProgressValue = 0;
            installed.DownloadSpeedText = string.Empty;
            installed.DownloadRemainingText = string.Empty;
            installed.IsUpdating = false;
            return;
        }

        SyncDownloadState(installed, remote);

        void OnRemotePropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(GameInfo.DownloadStatus):
                    installed.DownloadStatus = remote.DownloadStatus;
                    installed.IsUpdating = IsActiveTransferStatus(remote.DownloadStatus);
                    break;
                case nameof(GameInfo.DownloadProgressValue):
                    installed.DownloadProgressValue = remote.DownloadProgressValue;
                    break;
                case nameof(GameInfo.DownloadSpeedText):
                case nameof(GameInfo.DownloadSpeedBytesPerSec):
                    installed.DownloadSpeedText = remote.DownloadSpeedText;
                    break;
                case nameof(GameInfo.DownloadRemainingText):
                    installed.DownloadRemainingText = remote.DownloadRemainingText;
                    break;
            }
        }

        PropertyChangedEventHandler handler = OnRemotePropertyChanged;
        remote.PropertyChanged += handler;
        _remoteSubscriptions[installed] = (remote, handler);
    }

    private void DetachRemoteSubscription(InstalledGameInfo installed)
    {
        if (!_remoteSubscriptions.Remove(installed, out var entry)) return;
        entry.Remote.PropertyChanged -= entry.Handler;
    }

    private void DetachAllRemoteSubscriptions()
    {
        foreach (var (_, (remote, handler)) in _remoteSubscriptions)
            remote.PropertyChanged -= handler;
        _remoteSubscriptions.Clear();
    }

    private bool SafeHasHelpFolder(string gameName)
    {
        try
        {
            return HasHelpSubfolder(_contentService.GetGameDirectory(gameName));
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
            return false;
        }
    }

    private static bool HasHelpSubfolder(string gameDir)
    {
        if (!Directory.Exists(gameDir)) return false;
        return Directory.EnumerateDirectories(gameDir)
            .Any(d => string.Equals(Path.GetFileName(d), HelpFolderName, StringComparison.OrdinalIgnoreCase));
    }

    private async Task UpdateCoreAsync(InstalledGameInfo installedGame, bool navigateToLibrary)
    {
        var gameName = installedGame.Nombre;
        Logs.DebugLogManager($"Starting update: {gameName}.");
        var libraryGame = FindLibraryGame(gameName);
        if (libraryGame is null) return;

        if (!navigateToLibrary)
        {
            var signal = GetRunningSignal(gameName);
            if (signal != GameRunningSignal.NotRunning)
            {
                Logs.InfoLogManager($"Auto-update skipped for '{gameName}': game appears to be running ({signal}).");
                return;
            }
        }
        else if (!CanModifyInstalledGame(gameName, isSpecialVersionSwitch: false)) return;

        installedGame.IsUpdating = true;

        if (navigateToLibrary) NavigateToLibraryRequested?.Invoke();

        try
        {
            var args = CreateDownloadArgs(libraryGame);
            await _libraryViewModel.StartUpdateCoreAsync(args, confirmExecutableLock: false);
        }
        finally
        {
            var currentRemote = FindLibraryGame(gameName, installedGame.Id);
            installedGame.IsUpdating = currentRemote is not null && IsActiveTransferStatus(currentRemote.DownloadStatus);
        }

        Logs.DebugLogManager($"Update completed: {gameName}.");
    }

    [RelayCommand]
    private void NavigateToLibrary() => NavigateToLibraryRequested?.Invoke();

    [RelayCommand]
    private async Task SwitchToSpecialVersionAsync(string gameName)
    {
        Logs.DebugLogManager($"Switching to special version: {gameName}.");
        var installedGame = FindInstalledGame(gameName);
        if (installedGame is { CanSwitchSpecialVersion: false }) return;

        var libraryGame = FindLibraryGame(gameName);
        if (libraryGame is null) return;

        if (!CanModifyInstalledGame(gameName, isSpecialVersionSwitch: true)) return;

        NavigateToLibraryRequested?.Invoke();

        var args = CreateDownloadArgs(libraryGame);
        await _libraryViewModel.SwitchToSpecialVersionAsync(args, CancellationToken.None, confirmExecutableLock: false);
    }

    private bool CanModifyInstalledGame(string gameName, bool isSpecialVersionSwitch) =>
        _globalViewModel.CanModifyInstalledGame(
            gameName,
            _contentService,
            isSpecialVersionSwitch,
            confirmExecutableLock: true,
            (title, message) => _messageDialog.Show(title, message, MessageDialogIcon.Error),
            (title, message) => _messageDialog.Confirm(title, message, MessageDialogIcon.Error));

    [RelayCommand]
    private void Play(string gameName)
    {
        Logs.DebugLogManager($"Launching game: {gameName}.");
        string gameDir;
        try
        {
            gameDir = _contentService.GetGameDirectory(gameName);
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
            ShowGameExeNotFound();
            return;
        }

        if (!Directory.Exists(gameDir))
        {
            Logs.InfoLogManager($"Game directory not found for '{gameName}' at: {gameDir}");
            ShowGameExeNotFound();
            return;
        }

        var exePath = Path.Combine(gameDir, GlobalViewModel.GameExecutableName);
        if (!File.Exists(exePath))
        {
            Logs.InfoLogManager($"Game executable not found for '{gameName}' at: {exePath}");
            ShowGameExeNotFound();
            return;
        }

        try
        {
            var startTime = DateTime.UtcNow;
            var process = _launchProcess is not null
                ? _launchProcess(exePath)
                : Process.Start(new ProcessStartInfo(exePath) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exePath)! });
            if (process is not null)
            {
                Logs.InfoLogManager($"Game launched: {gameName} (PID: {process.Id}).");
                _mainWindowState.Minimize();
                TrackPlaySession(process, gameName, FindInstalledGame(gameName)?.Id ?? Guid.Empty, startTime);
            }
        }
        catch (Exception ex) { Logs.ErrorLogManager(ex); }
    }

    private void ShowGameExeNotFound()
    {
        var strings = SettingsViewModel.Instance.Strings;
        _messageDialog.Show(strings.GameExeNotFoundTitle, strings.GameExeNotFoundMessage, MessageDialogIcon.Error);
    }

    internal void TrackPlaySession(Process process, string gameName, Guid gameGuid, DateTime startTime)
    {
        var handled = 0;
        Task RunOnce() => Interlocked.Exchange(ref handled, 1) == 0
            ? OnGameExitedAsync(process, gameName, gameGuid, startTime)
            : Task.CompletedTask;

        var exitHandler = AsyncEventHandler.Wrap((_, _) => RunOnce());

        _globalViewModel.BeginPlaySession();
        _globalViewModel.TrackRunningGame(gameName, process);

        try
        {
            process.Exited += exitHandler;
            process.EnableRaisingEvents = true;
            Logs.DebugLogManager($"Tracking play session for: {gameName}.");

            if (process.HasExited) exitHandler.Invoke(process, EventArgs.Empty);
        }
        catch (Exception)
        {
            process.Exited -= exitHandler;
            if (Interlocked.Exchange(ref handled, 1) == 0)
            {
                _globalViewModel.UntrackRunningGame(gameName, process);
                _globalViewModel.EndPlaySession();
            }
            throw;
        }
    }

    internal GameRunningSignal GetRunningSignal(string gameName) =>
        _globalViewModel.GetRunningSignal(gameName, _contentService);

    private async Task OnGameExitedAsync(Process process, string gameName, Guid gameGuid, DateTime startTime)
    {
        using (process)
        {
            try
            {
                var minutes = (int)(DateTime.UtcNow - startTime).TotalMinutes;
                Logs.DebugLogManager($"Game process exited: {gameName}. Session: {minutes} min.");

                await RecordPlaySessionAsync(gameGuid, minutes).ConfigureAwait(false);
                ApplyPlaytimeAndRestoreWindow(gameName, minutes);
            }
            finally
            {
                _globalViewModel.UntrackRunningGame(gameName, process);
                _globalViewModel.EndPlaySession();
            }
        }
    }

    internal Task RecordPlaySessionAsync(Guid gameGuid, int minutes)
    {
        if (minutes <= 0 || gameGuid == Guid.Empty) return Task.CompletedTask;
        return _contentService.AddPlaytimeAsync(gameGuid, minutes);
    }

    private void ApplyPlaytimeAndRestoreWindow(string gameName, int minutes)
    {
        try
        {
            _uiDispatcher.Post(() =>
            {
                try
                {
                    if (minutes > 0)
                    {
                        var installedGame = FindInstalledGame(gameName);
                        installedGame?.PlaytimeMinutes += minutes;
                        var libraryGame = FindLibraryGame(gameName);
                        libraryGame?.PlaytimeMinutes += minutes;
                    }

                    _mainWindowState.Restore();
                }
                catch (Exception ex)
                {
                    Logs.ErrorLogManager(ex);
                }
            });
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }
    }

    [RelayCommand]
    private async Task OpenFolderAsync(string gameName)
    {
        Logs.DebugLogManager($"Opening folder for: {gameName}.");
        var path = _contentService.GetGameDirectory(gameName);

        if (!Directory.Exists(path))
        {
            Logs.InfoLogManager($"Game folder not found for '{gameName}', offering to download.");
            var strings = SettingsViewModel.Instance.Strings;
            var result = _messageDialog.Confirm(strings.FolderNotFoundTitle, strings.FolderNotFoundMessage, MessageDialogIcon.Information);

            if (result == true)
            {
                var libraryGame = FindLibraryGame(gameName);
                if (libraryGame is null) return;

                NavigateToLibraryRequested?.Invoke();
                var args = CreateDownloadArgs(libraryGame);
                await _libraryViewModel.StartDownloadCommand.ExecuteAsync(args);
            }
            return;
        }

        FolderLauncher.OpenFolder(path);
    }

    [RelayCommand]
    private void OpenHelpFolder(string gameName)
    {
        Logs.DebugLogManager($"Opening help folder for: {gameName}.");
        var gameDir = _contentService.GetGameDirectory(gameName);

        if (!Directory.Exists(gameDir))
        {
            Logs.DebugLogManager($"Game folder not found for: {gameName}.");
            return;
        }

        var helpDir = Directory.EnumerateDirectories(gameDir)
            .FirstOrDefault(d => string.Equals(Path.GetFileName(d), HelpFolderName, StringComparison.OrdinalIgnoreCase));

        if (helpDir is null)
        {
            Logs.DebugLogManager($"No help folder found for: {gameName}.");
            return;
        }

        FolderLauncher.OpenFolder(helpDir);
    }

    [RelayCommand]
    private async Task UninstallAsync(string gameName)
    {
        if (IsGameUpdating(gameName))
        {
            Logs.InfoLogManager($"Uninstall refused, an update is in progress for: {gameName}.");
            return;
        }

        var strings = SettingsViewModel.Instance.Strings;

        void ShowGameRunning() => _messageDialog.Show(strings.UninstallGameRunningTitle, string.Format(strings.UninstallGameRunningMessage, gameName), MessageDialogIcon.Error);

        var signal = GetRunningSignal(gameName);

        if (signal == GameRunningSignal.TrackedProcess)
        {
            Logs.InfoLogManager($"Uninstall refused, the launcher is still tracking a live process for: {gameName}.");
            ShowGameRunning();
            return;
        }

        var executableLocked = signal == GameRunningSignal.ExecutableLocked;
        if (executableLocked) Logs.InfoLogManager($"The executable of '{gameName}' is held open by another process; warning the user instead of refusing the uninstall.");

        var confirm = _messageDialog.Confirm(
            executableLocked ? strings.UninstallGameRunningTitle : strings.UninstallConfirmTitle,
            string.Format(executableLocked ? strings.UninstallMaybeRunningMessage : strings.UninstallConfirmMessage, gameName),
            executableLocked ? MessageDialogIcon.Error : MessageDialogIcon.Information);

        if (confirm != true)
        {
            Logs.DebugLogManager($"Uninstall cancelled by user: {gameName}.");
            return;
        }

        UninstallResult result;
        _globalViewModel.IsUninstalling = true;
        try { result = await UninstallCoreAsync(gameName); }
        finally { _globalViewModel.IsUninstalling = false; }

        switch (result.Outcome)
        {
            case UninstallOutcome.GameRunning:
                ShowGameRunning();
                break;

            case UninstallOutcome.FilesNotFound:
                _messageDialog.Show(strings.UninstallNotFoundTitle, strings.UninstallNotFoundMessage, MessageDialogIcon.Information);
                break;

            case UninstallOutcome.FilesLeftBehind:
                var leftoverMessage = result.RemainingEntries == 1 ? strings.UninstallErrorMessage : strings.UninstallErrorSeveralMessage;
                var openFolder = _messageDialog.Confirm(strings.UninstallErrorTitle, string.Format(leftoverMessage, gameName, result.BlockingPath, result.RemainingEntries), MessageDialogIcon.Error);
                if (openFolder == true) OpenLeftoverLocation(result.BlockingPath);
                break;

            case UninstallOutcome.NothingDeleted:
                var openBlocker = _messageDialog.Confirm(strings.UninstallBlockedTitle, string.Format(strings.UninstallBlockedMessage, gameName, result.BlockingPath), MessageDialogIcon.Error);
                if (openBlocker == true) OpenLeftoverLocation(result.BlockingPath);
                break;

            case UninstallOutcome.RegistryUpdateFailed:
                _messageDialog.Show(strings.UninstallErrorTitle, string.Format(strings.UninstallRegistryErrorMessage, gameName), MessageDialogIcon.Error);
                break;
        }
    }

    internal async Task<UninstallResult> UninstallCoreAsync(string gameName)
    {
        if (IsGameUpdating(gameName))
        {
            Logs.InfoLogManager($"Uninstall refused, an update is in progress for: {gameName}.");
            return new UninstallResult(UninstallOutcome.GameUpdating);
        }

        if (GetRunningSignal(gameName) == GameRunningSignal.TrackedProcess)
        {
            Logs.InfoLogManager($"Uninstall refused, the launcher is still tracking a live process for: {gameName}.");
            return new UninstallResult(UninstallOutcome.GameRunning);
        }

        Logs.InfoLogManager($"Uninstalling game: {gameName}.");
        var path = _contentService.GetGameDirectory(gameName);
        var folderExisted = Directory.Exists(path);

        var target = FindInstalledGame(gameName);
        target?.IsUninstalling = true;

        var deletion = folderExisted
            ? await Task.Run(() => DirectoryRemover.Delete(path, continuePastBlocked: true))
            : new DirectoryDeletionResult(Deleted: true, Attempts: 0);

        var blockingPath = deletion.BlockingPath ?? path;

        if (!deletion.Deleted)
        {
            if (deletion.Error is not null) Logs.ErrorLogManager(deletion.Error);

            if (deletion.DeletedEntries == 0)
            {
                Logs.ErrorLogManager($"Uninstall deleted nothing of '{gameName}' after {deletion.Attempts} attempt(s). Blocked at: {blockingPath}. The installation is untouched, so the game stays registered.");
                target?.IsUninstalling = false;
                return new UninstallResult(UninstallOutcome.NothingDeleted, blockingPath);
            }

            Logs.ErrorLogManager($"Uninstall could not delete every file of '{gameName}' after {deletion.Attempts} attempt(s): {deletion.RemainingEntries} item(s) left. Blocked at: {blockingPath}. Unregistering the game anyway so the user is not left with an entry that cannot be launched or removed.");
        }

        try
        {
            await _contentService.RemoveGameRegistryAsync(gameName);
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
            target?.IsUninstalling = false;
            return new UninstallResult(UninstallOutcome.RegistryUpdateFailed);
        }

        await _manifestStore.RemoveAsync(GameInfo.CreateGameId(gameName));

        if (target != null)
        {
            target.IsDeparting = true;
            await Task.Delay(_uninstallDeparture);
            target.IsUninstalling = false;
            DetachRemoteSubscription(target);
            InstalledGames.Remove(target);
            OnLocalGamesChanged();
        }

        var libraryGame = FindLibraryGame(gameName);
        libraryGame?.DownloadStatus = GameDownloadStatus.Available;

        if (!deletion.Deleted) return new UninstallResult(UninstallOutcome.FilesLeftBehind, deletion.RemainingEntries == 1 ? blockingPath : path, deletion.RemainingEntries);

        Logs.InfoLogManager($"Game uninstalled: {gameName}.");
        return new UninstallResult(folderExisted ? UninstallOutcome.Completed : UninstallOutcome.FilesNotFound);
    }

    private bool IsGameUpdating(string gameName)
    {
        var installed = FindInstalledGame(gameName);
        if (installed?.IsUpdating == true) return true;

        var remote = FindLibraryGame(gameName, installed?.Id ?? Guid.Empty);
        return remote is not null && IsActiveTransferStatus(remote.DownloadStatus);
    }

    private static void OpenLeftoverLocation(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;

        FolderLauncher.OpenFolder(Directory.Exists(path) ? path : Path.GetDirectoryName(path));
    }
}
