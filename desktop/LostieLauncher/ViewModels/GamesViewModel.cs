using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.Views.Dialogs;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace LostieLauncher.ViewModels;

public partial class GamesViewModel : ObservableObject, IDisposable
{
    private readonly IContentService _contentService;
    private readonly LibraryViewModel _libraryViewModel;
    private readonly GlobalViewModel _globalViewModel;
    private readonly IInstalledGameManifestStore _manifestStore;
    private readonly INetworkCostService _networkCostService;
    private readonly Action<string, string>? _showMessageDialog;
    private readonly Func<string, string, bool?>? _showConfirmDialog;
    private readonly Func<string, Process?>? _launchProcess;
    private readonly Func<GameDownloadArgs, Task>? _requestReinstall;

    private readonly Dictionary<InstalledGameInfo, (GameInfo Remote, PropertyChangedEventHandler Handler)> _remoteSubscriptions = [];
    private readonly HashSet<string> _verifyingGames = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _slowLaunches = new(StringComparer.OrdinalIgnoreCase);

    private const string HelpFolderName = "ayuda";
    private static readonly TimeSpan DefaultUninstallDeparture = GameCardTakeoverPolicy.EjectLoop + GameCardTakeoverPolicy.TakeoverFade;
    private static readonly TimeSpan DefaultLaunchStatusDelay = TimeSpan.FromMilliseconds(400);
    private readonly TimeSpan _uninstallDeparture;
    private readonly TimeSpan _launchStatusDelay;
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
        INetworkCostService networkCostService)
        : this(contentService, libraryViewModel, globalViewModel, manifestStore, networkCostService, DefaultUninstallDeparture)
    {
    }

    internal GamesViewModel(
        IContentService contentService,
        LibraryViewModel libraryViewModel,
        GlobalViewModel globalViewModel,
        IInstalledGameManifestStore manifestStore,
        INetworkCostService networkCostService,
        TimeSpan uninstallDeparture,
        Action<string, string>? showMessageDialog = null,
        Func<string, string, bool?>? showConfirmDialog = null,
        Func<string, Process?>? launchProcess = null,
        Func<GameDownloadArgs, Task>? requestReinstall = null,
        TimeSpan? launchStatusDelay = null)
    {
        _contentService = contentService;
        _libraryViewModel = libraryViewModel;
        _globalViewModel = globalViewModel;
        _manifestStore = manifestStore;
        _networkCostService = networkCostService;
        _uninstallDeparture = uninstallDeparture;
        _launchStatusDelay = launchStatusDelay ?? DefaultLaunchStatusDelay;
        _showMessageDialog = showMessageDialog;
        _showConfirmDialog = showConfirmDialog;
        _launchProcess = launchProcess;
        _requestReinstall = requestReinstall;
        _libraryViewModel.GameInstalled += OnGameInstalled;
        _libraryViewModel.PropertyChanged += OnLibraryPropertyChanged;
        InitialLoadTask = LoadInstalledGamesAsync(waitForLibrary: true);
    }

    public async Task RefreshAsync() => await LoadInstalledGamesAsync(waitForLibrary: false);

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

        foreach (var installed in InstalledGames)
            AttachRemoteProgress(installed, FindLibraryGame(installed.Id, installed.Nombre));
    }

    private async void OnGameInstalled(string gameName, string version, string? tipo)
    {
        try
        {
            var playtimes = await _contentService.GetAllPlaytimesAsync().ConfigureAwait(false);

            var app = Application.Current;
            if (app is null) return;

            app.Dispatcher.Invoke(() =>
            {
                var remote = _libraryViewModel.Games.FirstOrDefault(g => string.Equals(g.Nombre, gameName, StringComparison.OrdinalIgnoreCase));
                var local = new LocalGameInfo { Id = remote?.Id ?? Guid.Empty, Nombre = gameName, Version = version, Tipo = tipo };
                var info = BuildInstalledGameInfo(local, playtimes);

                var existing = InstalledGames.FirstOrDefault(g => string.Equals(g.Nombre, gameName, StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                {
                    DetachRemoteSubscription(existing);
                    InstalledGames.Remove(existing);
                }

                AttachRemoteProgress(info, remote);
                InstalledGames.Add(info);
            });

            Logs.DebugLogManager($"Games list updated after install: {gameName} {VersionUtils.FormatDisplayVersion(version)}{(tipo is not null ? $" ({tipo})" : "")}.");
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }
    }

    private async Task LoadInstalledGamesAsync(bool waitForLibrary = true)
    {
        IsLoading = true;

        try
        {
            if (waitForLibrary) await _libraryViewModel.LibraryLoadedTask;

            var localGames = await _contentService.GetLocalGamesAsync();
            var playtimes = await _contentService.GetAllPlaytimesAsync();

            DetachAllRemoteSubscriptions();
            List<InstalledGameInfo> installed = [.. localGames.Select(local => BuildInstalledGameInfo(local, playtimes))];
            foreach (var info in installed)
                AttachRemoteProgress(info, FindLibraryGame(info.Id, info.Nombre));

            InstalledGames = new ObservableCollection<InstalledGameInfo>(installed);
            Logs.DebugLogManager($"Installed games loaded: {InstalledGames.Count} games.");
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }
        finally
        {
            IsLoading = false;
        }

        if (!waitForLibrary || !SettingsViewModel.Instance.AutoUpdate) return;
        foreach (var game in InstalledGames.Where(g => g.HasUpdate && !g.IsSpecialVersion).ToList())
        {
            if (!InstalledGames.Contains(game)) continue;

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
        var installedGame = InstalledGames.FirstOrDefault(g => string.Equals(g.Nombre, gameName, StringComparison.OrdinalIgnoreCase));
        return installedGame is null ? Task.CompletedTask : UpdateCoreAsync(installedGame, navigateToLibrary: true);
    }

    internal InstalledGameInfo BuildInstalledGameInfo(LocalGameInfo local, IReadOnlyDictionary<Guid, int> playtimes)
    {
        var remote = FindLibraryGame(local.Id, local.Nombre);
        var hasUpdate = remote != null && Utils.VersionUtils.IsNewerVersion(remote.Version, local.Version);
        var playtimeMinutes = local.Id != Guid.Empty && playtimes.TryGetValue(local.Id, out var pt) ? pt : 0;

        return new InstalledGameInfo
        {
            Id = local.Id,
            Nombre = local.Nombre,
            InstalledVersion = local.Version,
            HasUpdate = hasUpdate,
            UpdateVersion = hasUpdate && remote != null ? remote.Version : string.Empty,
            Logo = remote?.Logo ?? string.Empty,
            Tipo = local.Tipo,
            IsInCatalogue = remote != null,
            PlaytimeMinutes = playtimeMinutes,
            HasHelpFolder = SafeHasHelpFolder(local.Nombre),
            IsLaunching = _slowLaunches.Contains(local.Nombre)
        };
    }

    private GameInfo? FindLibraryGame(Guid id, string gameName) =>
        _libraryViewModel.Games.FirstOrDefault(r => (id != Guid.Empty && r.Id == id) || string.Equals(r.Nombre, gameName, StringComparison.OrdinalIgnoreCase));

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
        var libraryGame = _libraryViewModel.Games.FirstOrDefault(g => string.Equals(g.Nombre, gameName, StringComparison.OrdinalIgnoreCase));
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
            var args = new GameDownloadArgs(libraryGame.GameId, libraryGame.Version, libraryGame.RutaRelativa);
            await _libraryViewModel.StartUpdateCoreAsync(args, confirmExecutableLock: false);
        }
        finally
        {
            var currentRemote = FindLibraryGame(installedGame.Id, gameName);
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
        var installedGame = InstalledGames.FirstOrDefault(g => string.Equals(g.Nombre, gameName, StringComparison.OrdinalIgnoreCase));
        if (installedGame is { CanSwitchSpecialVersion: false }) return;

        var libraryGame = _libraryViewModel.Games.FirstOrDefault(g => string.Equals(g.Nombre, gameName, StringComparison.OrdinalIgnoreCase));
        if (libraryGame is null) return;

        if (!CanModifyInstalledGame(gameName, isSpecialVersionSwitch: true)) return;

        NavigateToLibraryRequested?.Invoke();

        var args = new GameDownloadArgs(libraryGame.GameId, libraryGame.Version, libraryGame.RutaRelativa);
        await _libraryViewModel.SwitchToSpecialVersionAsync(args, CancellationToken.None, confirmExecutableLock: false);
    }

    private bool CanModifyInstalledGame(string gameName, bool isSpecialVersionSwitch) =>
        _globalViewModel.CanModifyInstalledGame(
            gameName,
            _contentService,
            isSpecialVersionSwitch,
            confirmExecutableLock: true,
            (title, message) => ShowMessageDialog(title, message, CustomMessageBoxIcon.Error),
            (title, message) => ShowConfirmDialog(title, message, CustomMessageBoxIcon.Error));

    private void ShowMessageDialog(string title, string message, CustomMessageBoxIcon icon)
    {
        if (_showMessageDialog is not null) _showMessageDialog(title, message);
        else CustomMessageBox.Show(title, message, CustomMessageBoxButton.OK, icon);
    }

    private bool? ShowConfirmDialog(string title, string message, CustomMessageBoxIcon icon) =>
        _showConfirmDialog is not null
            ? _showConfirmDialog(title, message)
            : CustomMessageBox.Show(title, message, CustomMessageBoxButton.YesNo, icon);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task PlayAsync(string gameName)
    {
        if (!_verifyingGames.Add(gameName)) return;

        using var statusCts = new CancellationTokenSource();
        var statusTask = ShowLaunchStatusAfterDelayAsync(gameName, statusCts.Token);
        string gameDir;
        var verified = false;
        var gameGuid = Guid.Empty;
        try
        {
            Logs.DebugLogManager($"Launching game: {gameName}.");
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

            var installedGame = InstalledGames.FirstOrDefault(g => string.Equals(g.Nombre, gameName, StringComparison.OrdinalIgnoreCase));
            gameGuid = installedGame?.Id ?? Guid.Empty;

            if (!Directory.Exists(gameDir))
            {
                Logs.InfoLogManager($"Game directory not found for '{gameName}' at: {gameDir}");
                ShowGameExeNotFound();
                return;
            }

            verified = await VerifyInstalledGameIntegrityAsync(gameName, gameDir);
        }
        finally
        {
            statusCts.Cancel();
            try { await statusTask; } catch (OperationCanceledException) { }
            SetGameLaunching(gameName, false);
            _verifyingGames.Remove(gameName);
        }

        if (!verified)
        {
            await HandleIntegrityMismatchAsync(gameName, gameGuid);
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
                SetMainWindowState(WindowState.Minimized);
                TrackPlaySession(process, gameName, gameGuid, startTime);
            }
        }
        catch (Exception ex) { Logs.ErrorLogManager(ex); }
    }

    private async Task ShowLaunchStatusAfterDelayAsync(string gameName, CancellationToken ct)
    {
        await Task.Delay(_launchStatusDelay, ct);
        if (!_verifyingGames.Contains(gameName)) return;

        SetGameLaunching(gameName, true);
    }

    private void SetGameLaunching(string gameName, bool isLaunching)
    {
        if (isLaunching) _slowLaunches.Add(gameName);
        else _slowLaunches.Remove(gameName);

        var installed = InstalledGames.FirstOrDefault(g => string.Equals(g.Nombre, gameName, StringComparison.OrdinalIgnoreCase));
        installed?.IsLaunching = isLaunching;
    }

    private void ShowGameExeNotFound()
    {
        var strings = SettingsViewModel.Instance.Strings;
        ShowMessageDialog(strings.GameExeNotFoundTitle, strings.GameExeNotFoundMessage, CustomMessageBoxIcon.Error);
    }

    private async Task<bool> VerifyInstalledGameIntegrityAsync(string gameName, string gameDir)
    {
        var gameId = GameInfo.CreateGameId(gameName);
        var lookup = await _manifestStore.ReadAsync(gameId);

        switch (lookup.Status)
        {
            case InstalledGameManifestLookupStatus.Found:
                var manifest = lookup.Manifest!;
                var verification = await InstalledGameIntegrity.VerifyAsync(gameDir, manifest);
                if (!verification.IsValid)
                {
                    Logs.ErrorLogManager($"Game integrity check failed for {gameName} ({gameId}): {verification.FailureReason}.");
                    return false;
                }

                if (verification.WasRefreshed && verification.Manifest is not null)
                    await RecordModificationTimesAsync(manifest, verification.Manifest);

                return true;

            case InstalledGameManifestLookupStatus.Corrupted:
                Logs.ErrorLogManager($"Game integrity manifest is unreadable for {gameName} ({gameId}); refusing launch.");
                return false;

            default:
                Logs.InfoLogManager($"No integrity manifest found for {gameId}; launching legacy installation.");
                return true;
        }
    }

    private async Task RecordModificationTimesAsync(InstalledGameManifest verified, InstalledGameManifest refreshed)
    {
        try
        {
            if (!await _manifestStore.ReplaceAsync(verified, refreshed))
                Logs.InfoLogManager($"Integrity manifest for {verified.GameId} changed during verification; not refreshed.");
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }
    }

    private async Task HandleIntegrityMismatchAsync(string gameName, Guid gameGuid)
    {
        var strings = SettingsViewModel.Instance.Strings;
        var libraryGame = FindLibraryGame(gameGuid, gameName);
        if (libraryGame is null)
        {
            ShowMessageDialog(strings.HashMismatchTitle, string.Format(strings.GameIntegrityMismatchMessage, gameName), CustomMessageBoxIcon.Error);
            return;
        }

        var confirm = ShowConfirmDialog(strings.HashMismatchTitle, string.Format(strings.GameIntegrityMismatchReinstallMessage, gameName), CustomMessageBoxIcon.Error);
        if (confirm != true) return;
        if (!CanModifyInstalledGame(gameName, isSpecialVersionSwitch: false)) return;

        NavigateToLibraryRequested?.Invoke();
        var args = new GameDownloadArgs(libraryGame.GameId, libraryGame.Version, libraryGame.RutaRelativa);
        if (_requestReinstall is not null) await _requestReinstall(args);
        else await _libraryViewModel.ReinstallAsync(args);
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
            var app = Application.Current;
            if (app is null) return;

            app.Dispatcher.BeginInvoke(() =>
            {
                try
                {
                    if (minutes > 0)
                    {
                        var installedGame = InstalledGames.FirstOrDefault(g => string.Equals(g.Nombre, gameName, StringComparison.OrdinalIgnoreCase));
                        installedGame?.PlaytimeMinutes += minutes;
                        var libraryGame = _libraryViewModel.Games.FirstOrDefault(g => string.Equals(g.Nombre, gameName, StringComparison.OrdinalIgnoreCase));
                        libraryGame?.PlaytimeMinutes += minutes;
                    }

                    if (app.MainWindow is { } mainWindow)
                    {
                        mainWindow.WindowState = WindowState.Normal;
                        mainWindow.Activate();
                    }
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

    private static void SetMainWindowState(WindowState state)
    {
        if (Application.Current?.MainWindow is { } mainWindow)
            mainWindow.WindowState = state;
    }

    [RelayCommand]
    private async Task OpenFolderAsync(string gameName)
    {
        Logs.DebugLogManager($"Opening folder for: {gameName}.");
        var path = _contentService.GetGameDirectory(gameName);

        if (!Directory.Exists(path))
        {
            Logs.InfoLogManager($"Game folder not found for '{gameName}', offering to download.");
            var result = CustomMessageBox.Show(SettingsViewModel.Instance.Strings.FolderNotFoundTitle, SettingsViewModel.Instance.Strings.FolderNotFoundMessage, CustomMessageBoxButton.YesNo, CustomMessageBoxIcon.Information);

            if (result == true)
            {
                var libraryGame = _libraryViewModel.Games.FirstOrDefault(g => string.Equals(g.Nombre, gameName, StringComparison.OrdinalIgnoreCase));
                if (libraryGame is null) return;

                NavigateToLibraryRequested?.Invoke();
                var args = new GameDownloadArgs(libraryGame.GameId, libraryGame.Version, libraryGame.RutaRelativa);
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

        void ShowGameRunning() => ShowMessageDialog(strings.UninstallGameRunningTitle, string.Format(strings.UninstallGameRunningMessage, gameName), CustomMessageBoxIcon.Error);

        var signal = GetRunningSignal(gameName);

        if (signal == GameRunningSignal.TrackedProcess)
        {
            Logs.InfoLogManager($"Uninstall refused, the launcher is still tracking a live process for: {gameName}.");
            ShowGameRunning();
            return;
        }

        var executableLocked = signal == GameRunningSignal.ExecutableLocked;
        if (executableLocked) Logs.InfoLogManager($"The executable of '{gameName}' is held open by another process; warning the user instead of refusing the uninstall.");

        var confirm = CustomMessageBox.Show(
            executableLocked ? strings.UninstallGameRunningTitle : strings.UninstallConfirmTitle,
            string.Format(executableLocked ? strings.UninstallMaybeRunningMessage : strings.UninstallConfirmMessage, gameName),
            CustomMessageBoxButton.YesNo,
            executableLocked ? CustomMessageBoxIcon.Error : CustomMessageBoxIcon.Information);

        if (confirm != true)
        {
            Logs.DebugLogManager($"Uninstall cancelled by user: {gameName}.");
            return;
        }

        var result = await UninstallCoreAsync(gameName);

        switch (result.Outcome)
        {
            case UninstallOutcome.GameRunning:
                ShowGameRunning();
                break;

            case UninstallOutcome.FilesNotFound:
                CustomMessageBox.Show(strings.UninstallNotFoundTitle, strings.UninstallNotFoundMessage, CustomMessageBoxButton.OK, CustomMessageBoxIcon.Information);
                break;

            case UninstallOutcome.FilesLeftBehind:
                var openFolder = CustomMessageBox.Show(strings.UninstallErrorTitle, string.Format(strings.UninstallErrorMessage, gameName, result.BlockingPath), CustomMessageBoxButton.YesNo, CustomMessageBoxIcon.Error);
                if (openFolder == true) OpenLeftoverLocation(result.BlockingPath);
                break;

            case UninstallOutcome.NothingDeleted:
                var openBlocker = CustomMessageBox.Show(strings.UninstallBlockedTitle, string.Format(strings.UninstallBlockedMessage, gameName, result.BlockingPath), CustomMessageBoxButton.YesNo, CustomMessageBoxIcon.Error);
                if (openBlocker == true) OpenLeftoverLocation(result.BlockingPath);
                break;

            case UninstallOutcome.RegistryUpdateFailed:
                CustomMessageBox.Show(strings.UninstallErrorTitle, string.Format(strings.UninstallRegistryErrorMessage, gameName), CustomMessageBoxButton.OK, CustomMessageBoxIcon.Error);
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

        var target = InstalledGames.FirstOrDefault(g => string.Equals(g.Nombre, gameName, StringComparison.OrdinalIgnoreCase));
        target?.IsUninstalling = true;

        var deletion = folderExisted
            ? await Task.Run(() => DirectoryRemover.Delete(path))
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

            Logs.ErrorLogManager($"Uninstall could not delete every file of '{gameName}' after {deletion.Attempts} attempt(s). Blocked at: {blockingPath}. Unregistering the game anyway so the user is not left with an entry that cannot be launched or removed.");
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
            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(IsListVisible));
        }

        var libraryGame = _libraryViewModel.Games.FirstOrDefault(g => string.Equals(g.Nombre, gameName, StringComparison.OrdinalIgnoreCase));
        libraryGame?.DownloadStatus = GameDownloadStatus.Available;

        if (!deletion.Deleted) return new UninstallResult(UninstallOutcome.FilesLeftBehind, blockingPath);

        Logs.InfoLogManager($"Game uninstalled: {gameName}.");
        return new UninstallResult(folderExisted ? UninstallOutcome.Completed : UninstallOutcome.FilesNotFound);
    }

    private bool IsGameUpdating(string gameName)
    {
        var installed = InstalledGames.FirstOrDefault(g => string.Equals(g.Nombre, gameName, StringComparison.OrdinalIgnoreCase));
        if (installed?.IsUpdating == true) return true;

        var remote = FindLibraryGame(installed?.Id ?? Guid.Empty, gameName);
        return remote is not null && IsActiveTransferStatus(remote.DownloadStatus);
    }

    private static void OpenLeftoverLocation(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;

        FolderLauncher.OpenFolder(Directory.Exists(path) ? path : Path.GetDirectoryName(path));
    }
}
