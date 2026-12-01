using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.Views.Dialogs;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace LostieLauncher.ViewModels;

public partial class GamesViewModel : ObservableObject, IDisposable
{
    private readonly IContentService _contentService;
    private readonly LibraryViewModel _libraryViewModel;
    private readonly GlobalViewModel _globalViewModel;

    private readonly ConcurrentDictionary<string, Process> _runningGames = new(StringComparer.OrdinalIgnoreCase);

    private const string HelpFolderName = "ayuda";
    private const string GameExecutableName = "Game.exe";
    private static readonly TimeSpan DefaultUninstallDeparture = GameCardTakeoverPolicy.EjectLoop + GameCardTakeoverPolicy.TakeoverFade;
    private readonly TimeSpan _uninstallDeparture;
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

    public GamesViewModel(IContentService contentService, LibraryViewModel libraryViewModel, GlobalViewModel globalViewModel)
        : this(contentService, libraryViewModel, globalViewModel, DefaultUninstallDeparture)
    {
    }

    internal GamesViewModel(IContentService contentService, LibraryViewModel libraryViewModel, GlobalViewModel globalViewModel, TimeSpan uninstallDeparture)
    {
        _contentService = contentService;
        _libraryViewModel = libraryViewModel;
        _globalViewModel = globalViewModel;
        _uninstallDeparture = uninstallDeparture;
        _libraryViewModel.GameInstalled += OnGameInstalled;
        _ = LoadInstalledGamesAsync(waitForLibrary: true);
    }

    public async Task RefreshAsync() => await LoadInstalledGamesAsync(waitForLibrary: false);

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _libraryViewModel.GameInstalled -= OnGameInstalled;
        GC.SuppressFinalize(this);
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
                if (existing != null) InstalledGames.Remove(existing);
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

            IEnumerable<InstalledGameInfo> installed = [.. localGames.Select(local => BuildInstalledGameInfo(local, playtimes))];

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
        foreach (var game in InstalledGames.Where(g => g.HasUpdate && !g.IsSpecialVersion).ToList()) await UpdateCoreAsync(game.Nombre, navigateToLibrary: false);
    }

    [RelayCommand]
    private Task UpdateAsync(string gameName) => UpdateCoreAsync(gameName, navigateToLibrary: true);

    internal InstalledGameInfo BuildInstalledGameInfo(LocalGameInfo local, IReadOnlyDictionary<Guid, int> playtimes)
    {
        var remote = _libraryViewModel.Games.FirstOrDefault(r => (local.Id != Guid.Empty && r.Id == local.Id) || string.Equals(r.Nombre, local.Nombre, StringComparison.OrdinalIgnoreCase));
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
            HasHelpFolder = SafeHasHelpFolder(local.Nombre)
        };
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

    private async Task UpdateCoreAsync(string gameName, bool navigateToLibrary)
    {
        Logs.DebugLogManager($"Starting update: {gameName}.");
        var libraryGame = _libraryViewModel.Games.FirstOrDefault(g => string.Equals(g.Nombre, gameName, StringComparison.OrdinalIgnoreCase));
        if (libraryGame is null) return;

        var installedGame = InstalledGames.FirstOrDefault(g => string.Equals(g.Nombre, gameName, StringComparison.OrdinalIgnoreCase));
        installedGame?.IsUpdating = true;

        if (navigateToLibrary) NavigateToLibraryRequested?.Invoke();

        var args = new GameDownloadArgs(libraryGame.GameId, libraryGame.Version, libraryGame.RutaRelativa);
        await _libraryViewModel.StartUpdateCommand.ExecuteAsync(args);

        installedGame?.IsUpdating = false;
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

        NavigateToLibraryRequested?.Invoke();

        var args = new GameDownloadArgs(libraryGame.GameId, libraryGame.Version, libraryGame.RutaRelativa);
        await _libraryViewModel.SwitchToSpecialVersionCommand.ExecuteAsync(args);
    }

    [RelayCommand]
    private void Play(string gameName)
    {
        Logs.DebugLogManager($"Launching game: {gameName}.");
        var exePath = Path.Combine(_contentService.GetGameDirectory(gameName), GameExecutableName);
        var installedGame = InstalledGames.FirstOrDefault(g => string.Equals(g.Nombre, gameName, StringComparison.OrdinalIgnoreCase));
        var gameGuid = installedGame?.Id ?? Guid.Empty;

        if (!File.Exists(exePath))
        {
            Logs.InfoLogManager($"Game executable not found for '{gameName}' at: {exePath}");
            CustomMessageBox.Show(SettingsViewModel.Instance.Strings.GameExeNotFoundTitle, SettingsViewModel.Instance.Strings.GameExeNotFoundMessage, CustomMessageBoxButton.OK, CustomMessageBoxIcon.Error);
            return;
        }

        try
        {
            var startTime = DateTime.UtcNow;
            var process = Process.Start(new ProcessStartInfo(exePath) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exePath)! });
            if (process is not null)
            {
                Logs.InfoLogManager($"Game launched: {gameName} (PID: {process.Id}).");
                SetMainWindowState(WindowState.Minimized);
                TrackPlaySession(process, gameName, gameGuid, startTime);
            }
        }
        catch (Exception ex) { Logs.ErrorLogManager(ex); }
    }

    internal void TrackPlaySession(Process process, string gameName, Guid gameGuid, DateTime startTime)
    {
        var handled = 0;
        Task RunOnce() => Interlocked.Exchange(ref handled, 1) == 0
            ? OnGameExitedAsync(process, gameName, gameGuid, startTime)
            : Task.CompletedTask;

        var exitHandler = AsyncEventHandler.Wrap((_, _) => RunOnce());

        _globalViewModel.BeginPlaySession();
        _runningGames[gameName] = process;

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
                UntrackRunningGame(gameName, process);
                _globalViewModel.EndPlaySession();
            }
            throw;
        }
    }

    private void UntrackRunningGame(string gameName, Process process) =>
        ((ICollection<KeyValuePair<string, Process>>)_runningGames).Remove(new KeyValuePair<string, Process>(gameName, process));

    internal GameRunningSignal GetRunningSignal(string gameName)
    {
        if (_runningGames.TryGetValue(gameName, out var process))
        {
            try
            {
                if (!process.HasExited) return GameRunningSignal.TrackedProcess;
            }
            catch (Exception ex)
            {
                Logs.DebugLogManager($"Tracked process for '{gameName}' was already disposed ({ex.GetType().Name}); falling back to the executable probe.");
            }
        }

        return FileLockProbe.IsLockedByAnotherProcess(SafeGetGameExecutablePath(gameName))
            ? GameRunningSignal.ExecutableLocked
            : GameRunningSignal.NotRunning;
    }

    private string? SafeGetGameExecutablePath(string gameName)
    {
        try
        {
            return Path.Combine(_contentService.GetGameDirectory(gameName), GameExecutableName);
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
            return null;
        }
    }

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
                UntrackRunningGame(gameName, process);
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
        var strings = SettingsViewModel.Instance.Strings;

        void ShowGameRunning() => CustomMessageBox.Show(strings.UninstallGameRunningTitle, string.Format(strings.UninstallGameRunningMessage, gameName), CustomMessageBoxButton.OK, CustomMessageBoxIcon.Error);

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

        if (target != null)
        {
            target.IsDeparting = true;
            await Task.Delay(_uninstallDeparture);
            target.IsUninstalling = false;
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

    private static void OpenLeftoverLocation(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;

        FolderLauncher.OpenFolder(Directory.Exists(path) ? path : Path.GetDirectoryName(path));
    }
}
