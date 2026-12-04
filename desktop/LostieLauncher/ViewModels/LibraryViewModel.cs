using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LostieLauncher.Content;
using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.Views.Dialogs;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace LostieLauncher.ViewModels;

public partial class LibraryViewModel : ObservableObject
{
    private readonly IContentService _contentService;
    private readonly ISettingsService _settingsService;
    private readonly IDownloadService _downloadService;
    private readonly GlobalViewModel _globalViewModel;
    private readonly DownloadOptions _downloadOptions;
    private readonly IDownloadLocationService _downloadLocationService;
    private readonly IDownloadLocationNotifier _downloadLocationNotifier;
    private readonly IInstalledGameManifestStore _manifestStore;
    private readonly Action<string, string>? _showMessageDialog;
    private readonly Func<string, string, bool?>? _showConfirmDialog;
    private readonly TaskCompletionSource _libraryLoadedTcs = new();
    private readonly SemaphoreSlim _loadGate = new(1, 1);

    private readonly Dictionary<string, DownloadSession> _sessions = [];
    private DownloadSession? _activeSession;

    private const string DownloadsFolderName = ".downloads";

    private static readonly Regex ArchivoFormatRegex = new(@"^[A-Za-z0-9._-]+\.zip$", RegexOptions.Compiled);

    public event Action<string, string, string?>? GameInstalled;
    public event Action<string>? ScrollToGameRequested;
    public event Action? RetryCompleted;
    public string? PendingScrollGameId { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(IsListVisible))]
    public partial ObservableCollection<GameInfo> Games { get; set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(IsListVisible))]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOutOfDateWarningVisible))]
    [NotifyPropertyChangedFor(nameof(IsEmptyUnavailable))]
    public partial bool IsContentStale { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOutOfDateWarningVisible))]
    [NotifyPropertyChangedFor(nameof(IsEmptyUnavailable))]
    public partial bool IsOfflineMode { get; set; }

    public bool IsEmpty => !IsLoading && Games.Count == 0;
    public bool IsListVisible => !IsLoading && Games.Count > 0;
    public bool IsOutOfDateWarningVisible => IsContentStale && !IsOfflineMode;
    public bool IsEmptyUnavailable => IsContentStale || IsOfflineMode;

    public Task LibraryLoadedTask => _libraryLoadedTcs.Task;

    public LibraryViewModel(IContentService contentService, ISettingsService settingsService,
        IDownloadService downloadService, GlobalViewModel globalViewModel, DownloadOptions downloadOptions,
        IDownloadLocationService downloadLocationService, IDownloadLocationNotifier downloadLocationNotifier,
        IInstalledGameManifestStore manifestStore)
        : this(contentService, settingsService, downloadService, globalViewModel, downloadOptions,
            downloadLocationService, downloadLocationNotifier, manifestStore, showMessageDialog: null)
    {
    }

    internal LibraryViewModel(IContentService contentService, ISettingsService settingsService,
        IDownloadService downloadService, GlobalViewModel globalViewModel, DownloadOptions downloadOptions,
        IDownloadLocationService downloadLocationService, IDownloadLocationNotifier downloadLocationNotifier,
        IInstalledGameManifestStore manifestStore,
        Action<string, string>? showMessageDialog, Func<string, string, bool?>? showConfirmDialog = null)
    {
        _contentService = contentService;
        _settingsService = settingsService;
        _downloadService = downloadService;
        _globalViewModel = globalViewModel;
        _downloadOptions = downloadOptions;
        _downloadLocationService = downloadLocationService;
        _downloadLocationNotifier = downloadLocationNotifier;
        _manifestStore = manifestStore;
        _showMessageDialog = showMessageDialog;
        _showConfirmDialog = showConfirmDialog;
        _globalViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(GlobalViewModel.IsDownloading) or nameof(GlobalViewModel.IsRefreshing))
                RetryCommand.NotifyCanExecuteChanged();
        };
        _ = LoadGamesAsync();
    }

    partial void OnIsLoadingChanged(bool value) => RetryCommand.NotifyCanExecuteChanged();

    public Task<bool> RefreshAsync(bool forceFlagRefresh = false, bool showLoading = true) =>
        LoadGamesAsync(forceFlagRefresh, showLoading);

    [RelayCommand(CanExecute = nameof(CanRetry))]
    private async Task RetryAsync()
    {
        if (await LoadGamesAsync(forceFlagRefresh: true, showLoading: true))
            RetryCompleted?.Invoke();
    }

    private bool CanRetry() => !IsLoading && !_globalViewModel.IsDownloading && !_globalViewModel.IsRefreshing;

    private async Task<bool> LoadGamesAsync(bool forceFlagRefresh = false, bool showLoading = true)
    {
        await _loadGate.WaitAsync();
        if (showLoading) IsLoading = true;

        try
        {
            var catalogue = await _contentService.GetGamesAsync(forceFlagRefresh);
            var localGames = await _contentService.GetLocalGamesAsync();
            var playtimes = await _contentService.GetAllPlaytimesAsync();

            if (!showLoading && _globalViewModel.IsDownloading)
                return false;

            if (catalogue.Outcome == CatalogueOutcome.Loaded)
            {
                ApplyLocalState(catalogue.Games, localGames, playtimes);
                RestoreLiveSessions(catalogue.Games);
                Games = new ObservableCollection<GameInfo>(catalogue.Games);
                IsContentStale = false;
                IsOfflineMode = false;
                Logs.DebugLogManager($"Games library loaded: {catalogue.Games.Count} games.");

                PurgeStaleDownloads(catalogue.Games);
                return true;
            }

            ApplyLocalState(Games, localGames, playtimes);
            IsContentStale = true;
            IsOfflineMode = catalogue.Outcome == CatalogueOutcome.Blocked;
            Logs.DebugLogManager($"Games library refresh did not succeed ({catalogue.Outcome}); preserving {Games.Count} cached game(s).");
            return false;
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
            IsContentStale = true;
            return false;
        }
        finally
        {
            if (showLoading) IsLoading = false;
            _libraryLoadedTcs.TrySetResult();
            _loadGate.Release();
        }
    }

    private static void ApplyLocalState(IEnumerable<GameInfo> games, List<LocalGameInfo> localGames, Dictionary<Guid, int> playtimes)
    {
        var installedById = localGames
            .Where(g => g.Id != Guid.Empty)
            .ToDictionary(g => g.Id);
        var installedByName = localGames
            .Where(g => g.Id == Guid.Empty)
            .ToDictionary(g => g.Nombre, StringComparer.OrdinalIgnoreCase);

        foreach (var game in games)
        {
            var local =
                (game.Id != Guid.Empty && installedById.TryGetValue(game.Id, out var byId)) ? byId :
                installedByName.TryGetValue(game.Nombre, out var byName) ? byName : null;

            if (game.DownloadStatus is GameDownloadStatus.Available or GameDownloadStatus.Downloaded or GameDownloadStatus.UpdateAvailable)
            {
                game.DownloadStatus = local is null
                    ? GameDownloadStatus.Available
                    : Utils.VersionUtils.IsNewerVersion(game.Version, local.Version)
                        ? GameDownloadStatus.UpdateAvailable
                        : GameDownloadStatus.Downloaded;
            }

            game.PlaytimeMinutes = game.Id != Guid.Empty && playtimes.TryGetValue(game.Id, out var pt) ? pt : 0;
        }
    }

    private void RestoreLiveSessions(IEnumerable<GameInfo> games)
    {
        if (_sessions.Count == 0) return;

        foreach (var game in games)
        {
            if (!_sessions.TryGetValue(game.GameId, out var session)) continue;

            var previous = session.Game;
            if (previous.DownloadStatus is GameDownloadStatus.Downloading or GameDownloadStatus.Paused or GameDownloadStatus.VerifyingIntegrity or GameDownloadStatus.Extracting)
            {
                game.DownloadStatus = previous.DownloadStatus;
                game.DownloadProgressValue = previous.DownloadProgressValue;
                game.DownloadSpeedBytesPerSec = previous.DownloadSpeedBytesPerSec;
                game.DownloadRemainingText = previous.DownloadRemainingText;
            }

            session.Game = game;
        }
    }

    private void SyncPausedDownloadState() =>
        _globalViewModel.HasPausedDownloads = _sessions.Values.Any(s => s.Game.DownloadStatus == GameDownloadStatus.Paused);

    [RelayCommand]
    private async Task StartDownloadAsync(GameDownloadArgs args, CancellationToken ct)
    {
        if (_globalViewModel.IsDownloading)
        {
            Logs.DebugLogManager($"Download request ignored for {args.GameId}: another download is already active.");
            return;
        }

        if (!await EnsureServerActionsAvailableAsync()) return;

        var game = Games.FirstOrDefault(g => g.GameId == args.GameId);
        if (game is null) return;

        if (game.DownloadStatus == GameDownloadStatus.Paused && _sessions.TryGetValue(game.GameId, out var paused))
        {
            if (paused.IsUpdate && !CanModifyInstalledGame(game.Nombre, paused.SpecialConfig is not null, confirmExecutableLock: true))
                return;

            paused.Game = game;
            await ExecuteDownloadAndInstallAsync(paused);
            return;
        }

        var strings = SettingsViewModel.Instance.Strings;
        var downloadPath = _contentService.GetGameDirectory(game.Nombre);

        var confirmed = DownloadConfirmDialog.Show(game, args, downloadPath, strings);
        if (confirmed is null) return;

        args = confirmed;
        SpecialVersionConfig? specialConfig = null;
        string url;

        if (args.Key is { } key)
        {
            var (config, error) = await ResolveSpecialVersionConfigAsync(game, key, strings, ct);
            if (config is null)
            {
                if (error is not null)
                    CustomMessageBox.Show(error.Value.Title, error.Value.Message, CustomMessageBoxButton.OK, CustomMessageBoxIcon.Error);
                return;
            }

            specialConfig = config;
            args = args with { Version = config.Version };
            url = $"{_downloadOptions.BaseUrl}/{key}/{config.Archivo}";
        }
        else
        {
            url = $"{_downloadOptions.BaseUrl}{args.RutaRelativa}";
        }

        var downloadType = specialConfig is not null ? $" ({specialConfig.Tipo})" : " (regular)";
        Logs.DebugLogManager($"Starting download session for {args.GameId}{downloadType}.");
        await StartSessionAsync(game, args, url, specialConfig, isUpdate: false);
    }

    internal async Task ReinstallAsync(GameDownloadArgs args, CancellationToken ct = default)
    {
        PendingScrollGameId = args.GameId;
        ScrollToGameRequested?.Invoke(args.GameId);
        try
        {
            await StartDownloadAsync(args, ct);
        }
        finally
        {
            PendingScrollGameId = null;
        }
    }

    [RelayCommand]
    private Task StartUpdateAsync(GameDownloadArgs args) => StartUpdateCoreAsync(args, confirmExecutableLock: true);

    internal async Task StartUpdateCoreAsync(GameDownloadArgs args, bool confirmExecutableLock)
    {
        if (_globalViewModel.IsDownloading)
        {
            Logs.DebugLogManager($"Update request ignored for {args.GameId}: another download is already active.");
            return;
        }

        var game = Games.FirstOrDefault(g => g.GameId == args.GameId);
        if (game is null) return;

        if (!CanModifyInstalledGame(game.Nombre, isSpecialVersionSwitch: false, confirmExecutableLock)) return;
        if (!await EnsureServerActionsAvailableAsync()) return;

        var url = $"{_downloadOptions.BaseUrl}{args.RutaRelativa}";

        Logs.DebugLogManager($"Starting update session for {args.GameId}.");
        PendingScrollGameId = args.GameId;
        ScrollToGameRequested?.Invoke(args.GameId);
        await StartSessionAsync(game, args, url, specialConfig: null, isUpdate: true);
        PendingScrollGameId = null;
    }

    internal async Task SwitchToSpecialVersionAsync(GameDownloadArgs args, CancellationToken ct, bool confirmExecutableLock)
    {
        if (_globalViewModel.IsDownloading)
        {
            Logs.InfoLogManager($"Special version request blocked for {args.GameId}: another download is active.");
            var busyStrings = SettingsViewModel.Instance.Strings;
            ShowMessageDialog(busyStrings.UpdateCheckBusyTitle, busyStrings.SpecialVersionBusyMessage, CustomMessageBoxIcon.Information);
            return;
        }

        var game = Games.FirstOrDefault(g => g.GameId == args.GameId);
        if (game is null) return;

        if (!CanModifyInstalledGame(game.Nombre, isSpecialVersionSwitch: true, confirmExecutableLock)) return;
        if (!await EnsureServerActionsAvailableAsync()) return;

        var strings = SettingsViewModel.Instance.Strings;
        var key = SpecialVersionDialog.Show(strings);
        if (key is null)
        {
            Logs.DebugLogManager($"Special version switch cancelled by user for {args.GameId}.");
            return;
        }

        var (config, error) = await ResolveSpecialVersionConfigAsync(game, key, strings, ct);
        if (config is null)
        {
            if (error is not null)
                CustomMessageBox.Show(error.Value.Title, error.Value.Message, CustomMessageBoxButton.OK, CustomMessageBoxIcon.Error);
            return;
        }

        var switchArgs = new GameDownloadArgs(args.GameId, config.Version, args.RutaRelativa, key);
        var url = $"{_downloadOptions.BaseUrl}/{key}/{config.Archivo}";

        Logs.DebugLogManager($"Starting special version switch session for {args.GameId} ({config.Tipo} {VersionUtils.FormatDisplayVersion(config.Version)}).");
        PendingScrollGameId = args.GameId;
        ScrollToGameRequested?.Invoke(args.GameId);
        await StartSessionAsync(game, switchArgs, url, config, isUpdate: true);
        PendingScrollGameId = null;
    }

    internal Task StartSessionAsync(GameInfo game, GameDownloadArgs args, string url, SpecialVersionConfig? specialConfig, bool isUpdate)
    {
        var current = Games.FirstOrDefault(g => g.GameId == game.GameId) ?? game;
        return ExecuteDownloadAndInstallAsync(CreateSession(current, args, url, specialConfig, isUpdate));
    }

    private DownloadSession CreateSession(GameInfo game, GameDownloadArgs args, string url, SpecialVersionConfig? specialConfig, bool isUpdate)
    {
        var session = new DownloadSession
        {
            GameId = game.GameId,
            GameGuid = game.Id,
            GameName = game.Nombre,
            Game = game,
            Args = args,
            SpecialConfig = specialConfig,
            ExpectedHash = specialConfig?.Sha256 ?? game.Sha256,
            Url = url,
            ZipPath = BuildZipPath(args),
            ExtractDir = _contentService.GetGameDirectory(game.Nombre),
            IsUpdate = isUpdate,
        };

        if (_sessions.TryGetValue(game.GameId, out var previous) && !ReferenceEquals(previous, session))
            previous.Cts?.Dispose();

        _sessions[game.GameId] = session;
        SyncPausedDownloadState();
        return session;
    }

    private string BuildZipPath(GameDownloadArgs args) => Path.Combine(GetDownloadsDirectory(), Utils.DownloadPathUtils.GetZipFileName(args));

    private string GetDownloadsDirectory() => Path.Combine(_settingsService.GetGamesRootDirectory(), DownloadsFolderName);

    private void PurgeStaleDownloads(IReadOnlyCollection<GameInfo> catalog)
    {
        if (catalog.Count == 0) return;

        try
        {
            var downloadsDirectory = GetDownloadsDirectory();
            if (!Directory.Exists(downloadsDirectory)) return;

            var entries = new DirectoryInfo(downloadsDirectory)
                .EnumerateFiles()
                .Select(file => new DownloadCacheEntry(file.Name, file.LastWriteTimeUtc));
            var knownGameIds = catalog.Select(game => game.GameId)
                .Concat(_sessions.Keys)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var stale = DownloadCachePolicy.SelectStaleFiles(entries, knownGameIds, DateTime.UtcNow, DownloadCachePolicy.DefaultMaxAge);
            if (stale.Count == 0) return;

            var purged = 0;
            foreach (var fileName in stale)
            {
                try
                {
                    File.Delete(Path.Combine(downloadsDirectory, fileName));
                    purged++;
                }
                catch (Exception ex)
                {
                    Logs.ErrorLogManager(ex);
                }
            }

            Logs.InfoLogManager($"Purged {purged} stale file(s) from the downloads cache.");
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }
    }

    private async Task ExecuteDownloadAndInstallAsync(DownloadSession session)
    {
        if (!EnsureDownloadDirectoryUsable(session))
        {
            if (session.Game.DownloadStatus != GameDownloadStatus.Paused) RemoveSession(session);
            return;
        }

        await TransferAndInstallAsync(session, allowArchiveReuse: true);
    }

    private async Task TransferAndInstallAsync(DownloadSession session, bool allowArchiveReuse)
    {
        session.Game.DownloadStatus = GameDownloadStatus.Downloading;
        session.Game.DownloadProgressValue = 0;
        _globalViewModel.IsDownloading = true;
        _activeSession = session;
        SyncPausedDownloadState();

        try
        {
            Logs.DebugLogManager($"Executing download/install: {session.Args.GameId} {VersionUtils.FormatDisplayVersion(session.Args.Version)}.");
            session.IsCancelling = false;
            session.Cts?.Dispose();
            session.Cts = new CancellationTokenSource();

            var progress = new Progress<DownloadProgressInfo>(p =>
            {
                var target = session.Game;
                target.DownloadProgressValue = p.Percent;
                target.DownloadSpeedBytesPerSec = p.BytesPerSecond;
                target.DownloadRemainingText = p.BytesPerSecond > 0 && p.TotalBytes > 0
                    ? $"· {FormatRemainingTime((p.TotalBytes - p.DownloadedBytes) / p.BytesPerSecond)}"
                    : string.Empty;
            });

            var isSpecial = session.SpecialConfig is not null;
            var reuseArchive = allowArchiveReuse && File.Exists(session.ZipPath);
            Logs.InfoLogManager($"{(reuseArchive ? "Reusing the downloaded archive" : "Downloading")}: {session.Args.GameId} {VersionUtils.FormatDisplayVersion(session.Args.Version)}{(isSpecial ? $" (special: {session.SpecialConfig!.Tipo})" : "")}.");
            var result = reuseArchive
                ? DownloadResult.Succeeded()
                : await _downloadService.DownloadAsync(session.Url, session.ZipPath, progress, session.Cts.Token);

            switch (result.Outcome)
            {
                case DownloadOutcome.Success:
                    await HandleDownloadSuccessAsync(session, reuseArchive);
                    break;
                case DownloadOutcome.Cancelled:
                    HandleDownloadCancelled(session);
                    break;
                case DownloadOutcome.Failed:
                    HandleDownloadFailed(session, result.ErrorMessage);
                    break;
                case DownloadOutcome.PermissionDenied:
                    HandleDownloadPermissionDenied(session);
                    break;
            }
        }
        finally
        {
            if (_activeSession is null || ReferenceEquals(_activeSession, session))
            {
                _activeSession = null;
                _globalViewModel.IsDownloading = false;
            }

            session.Game.DownloadSpeedBytesPerSec = 0;
            session.Game.DownloadRemainingText = string.Empty;
        }
    }

    private bool EnsureDownloadDirectoryUsable(DownloadSession session)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var directory in GetDirectoriesToProbe(session))
        {
            if (string.IsNullOrEmpty(directory) || !seen.Add(directory)) continue;

            var probe = _downloadLocationService.Probe(directory);
            if (probe.IsUsable) continue;

            Logs.ErrorLogManager($"Download blocked for {session.Args.GameId}: '{probe.Directory}' failed the pre-flight at {probe.Outcome} ({probe.Error}).");
            _downloadLocationNotifier.NotifyDirectoryNotUsable(probe);
            return false;
        }

        return true;
    }

    private static IEnumerable<string?> GetDirectoriesToProbe(DownloadSession session)
    {
        yield return Path.GetDirectoryName(session.ZipPath);
        yield return Path.GetDirectoryName(session.ExtractDir);
        if (Directory.Exists(session.ExtractDir)) yield return session.ExtractDir;
    }

    private async Task<bool> EnsureServerActionsAvailableAsync()
    {
        var blocked = await _contentService.IsServerActionBlockedAsync();
        IsOfflineMode = blocked;
        if (!blocked) return true;

        Logs.InfoLogManager("Server-backed action blocked by maintenance flag.");
        var strings = SettingsViewModel.Instance.Strings;
        ShowMessageDialog(strings.ServerActionsUnavailableTitle, strings.ServerActionsUnavailableMessage, CustomMessageBoxIcon.Information);
        return false;
    }

    private void ShowMessageDialog(string title, string message, CustomMessageBoxIcon icon)
    {
        if (_showMessageDialog is not null) _showMessageDialog(title, message);
        else CustomMessageBox.Show(title, message, CustomMessageBoxButton.OK, icon);
    }

    private bool? ShowConfirmDialog(string title, string message, CustomMessageBoxIcon icon, CancellationToken cancellationToken = default) =>
        _showConfirmDialog is not null
            ? _showConfirmDialog(title, message)
            : CustomMessageBox.Show(title, message, CustomMessageBoxButton.YesNo, icon, cancellationToken: cancellationToken);

    private bool CanModifyInstalledGame(string gameName, bool isSpecialVersionSwitch, bool confirmExecutableLock) =>
        _globalViewModel.CanModifyInstalledGame(
            gameName,
            _contentService,
            isSpecialVersionSwitch,
            confirmExecutableLock,
            (title, message) => ShowMessageDialog(title, message, CustomMessageBoxIcon.Error),
            (title, message) => ShowConfirmDialog(title, message, CustomMessageBoxIcon.Error));

    private async Task HandleDownloadSuccessAsync(DownloadSession session, bool reusedArchive)
    {
        var extracted = false;
        var manifestWritten = false;
        IReadOnlyDictionary<string, InstalledGameFileDigest>? digests = null;
        var ct = session.Cts?.Token ?? CancellationToken.None;
        try
        {
            Logs.InfoLogManager($"Download complete, extracting: {session.Args.GameId}.");

            await using (var archive = GameArchiveInstaller.OpenArchive(session.ZipPath))
            {
                if (await VerifyIntegrityAsync(session.Game, archive, session.ExpectedHash, ct))
                {
                    session.Game.DownloadStatus = GameDownloadStatus.Extracting;
                    session.Game.DownloadProgressValue = 0;
                    session.Game.DownloadRemainingText = string.Empty;

                    digests = await GameArchiveInstaller.ExtractAsync(
                        archive, session.ExtractDir, new Progress<int>(p => session.Game.DownloadProgressValue = p), ct, _downloadOptions.ExtractionLimits);
                    extracted = true;
                }
            }

            try { File.Delete(session.ZipPath); } catch (Exception ex) { Logs.ErrorLogManager(ex); }

            if (!extracted)
            {
                if (reusedArchive)
                {
                    Logs.InfoLogManager($"The reused archive for {session.Args.GameId} failed verification; downloading it again.");
                    await TransferAndInstallAsync(session, allowArchiveReuse: false);
                    return;
                }

                Logs.ErrorLogManager(InstalledGameIntegrity.IsValidSha256(session.ExpectedHash)
                    ? $"Hash mismatch for {session.Args.GameId}. Expected: {session.ExpectedHash}"
                    : $"Integrity verification refused for {session.Args.GameId}: no valid SHA-256 available in catalog/config.");
                ResetDownloadState(session);
                var strings = SettingsViewModel.Instance.Strings;
                ShowMessageDialog(strings.HashMismatchTitle, strings.HashMismatchMessage, CustomMessageBoxIcon.Error);
                return;
            }

            var tipo = session.SpecialConfig?.Tipo;
            var initialManifest = new InstalledGameManifest(
                session.GameId,
                session.GameGuid,
                session.GameName,
                session.Args.Version,
                tipo,
                digests!);
            var finalManifest = await WithFinalModificationTimesAsync(session.ExtractDir, initialManifest);
            await _manifestStore.WriteAsync(finalManifest);
            manifestWritten = true;
            await _contentService.RegisterGameAsync(session.GameGuid, session.GameName, session.Args.Version, tipo);

            session.Game.DownloadStatus = GameDownloadStatus.Downloaded;
            session.Game.DownloadProgressValue = 100;
            RemoveSession(session);
            Logs.InfoLogManager($"Game installed: {session.Args.GameId} {VersionUtils.FormatDisplayVersion(session.Args.Version)}{(tipo is not null ? $" ({tipo})" : "")}.");
            GameInstalled?.Invoke(session.GameName, session.Args.Version, tipo);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            Logs.InfoLogManager($"Installation cancelled: {session.Args.GameId}.");
            CleanupDownloadFiles(session);
            ResetDownloadState(session);
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
            var permissionDenied = !extracted && IsExtractionPermissionError(ex, session.ExtractDir);
            if (extracted && !session.IsUpdate)
            {
                await TryRollbackExtractedDirectoryAsync(session.ExtractDir);
                if (manifestWritten) await _manifestStore.RemoveAsync(session.GameId);
            }
            ResetDownloadState(session);
            ShowInstallationFailedDialog(permissionDenied);
        }
    }

    private static async Task<InstalledGameManifest> WithFinalModificationTimesAsync(string extractDir, InstalledGameManifest manifest)
    {
        var verification = await InstalledGameIntegrity.VerifyAsync(extractDir, manifest).ConfigureAwait(false);
        if (verification.IsValid && verification.Manifest is not null)
            return verification.Manifest;

        Logs.ErrorLogManager($"Installed files of {manifest.GameId} changed after extraction: {verification.FailureReason}.");
        return manifest;
    }

    internal bool IsExtractionPermissionError(Exception ex, string extractDir)
    {
        if (ex is UnauthorizedAccessException) return true;
        if (ex is not IOException || ex.HResult != unchecked((int)0x80070005)) return false;

        var parentDir = Path.GetDirectoryName(extractDir);
        if (!string.IsNullOrEmpty(parentDir) && Directory.Exists(parentDir) && !_downloadLocationService.Probe(parentDir).IsUsable)
            return true;

        return Directory.Exists(extractDir) && !_downloadLocationService.Probe(extractDir).IsUsable;
    }

    private static async Task TryRollbackExtractedDirectoryAsync(string extractDir)
    {
        try
        {
            if (!Directory.Exists(extractDir)) return;

            var result = await Task.Run(() => DirectoryRemover.Delete(extractDir));
            if (!result.Deleted)
                Logs.ErrorLogManager($"Could not roll back extracted directory '{extractDir}' after {result.Attempts} attempt(s). Blocked at: {result.BlockingPath}.");
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }
    }

    private void ShowInstallationFailedDialog(bool permissionDenied)
    {
        try
        {
            var strings = SettingsViewModel.Instance.Strings;
            var (title, message) = permissionDenied
                ? (strings.DownloadPermissionDeniedTitle, strings.DownloadPermissionDeniedMessage)
                : (strings.InstallationErrorTitle, strings.InstallationErrorMessage);
            ShowMessageDialog(title, message, CustomMessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }
    }

    internal static async Task<bool> VerifyIntegrityAsync(GameInfo game, Stream archive, string? expectedHash, CancellationToken ct = default)
    {
        if (!InstalledGameIntegrity.IsValidSha256(expectedHash)) return false;

        game.DownloadStatus = GameDownloadStatus.VerifyingIntegrity;
        var actualHash = Convert.ToHexString(await SHA256.HashDataAsync(archive, ct));
        return actualHash.Equals(expectedHash, StringComparison.OrdinalIgnoreCase);
    }

    private void HandleDownloadCancelled(DownloadSession session)
    {
        if (session.IsCancelling)
        {
            Logs.InfoLogManager($"Download cancelled: {session.Args.GameId}.");
            CleanupDownloadFiles(session);
            ResetDownloadState(session);
        }
        else
        {
            Logs.InfoLogManager($"Download paused: {session.Args.GameId}.");
            session.Game.DownloadStatus = GameDownloadStatus.Paused;
            SyncPausedDownloadState();
        }
    }

    private void HandleDownloadFailed(DownloadSession session, string? errorMessage)
    {
        var strings = SettingsViewModel.Instance.Strings;
        Logs.ErrorLogManager($"Download failed: {session.Args.GameId}: {errorMessage}");
        ResetDownloadState(session);
        CustomMessageBox.Show(strings.DownloadErrorTitle, strings.DownloadErrorMessage, CustomMessageBoxButton.OK, CustomMessageBoxIcon.Error);
    }

    private void HandleDownloadPermissionDenied(DownloadSession session)
    {
        var strings = SettingsViewModel.Instance.Strings;
        Logs.ErrorLogManager($"Download failed due to insufficient permissions on the download path: {session.Args.GameId}.");
        CleanupDownloadFiles(session);
        ResetDownloadState(session);
        CustomMessageBox.Show(strings.DownloadPermissionDeniedTitle, strings.DownloadPermissionDeniedMessage, CustomMessageBoxButton.OK, CustomMessageBoxIcon.Error);
    }

    private void ResetDownloadState(DownloadSession session)
    {
        session.Game.DownloadStatus = session.IsUpdate ? GameDownloadStatus.UpdateAvailable : GameDownloadStatus.Available;
        session.Game.DownloadProgressValue = 0;
        RemoveSession(session);
    }

    private void RemoveSession(DownloadSession session)
    {
        session.Cts?.Dispose();
        session.Cts = null;
        _sessions.Remove(session.GameId);
        if (ReferenceEquals(_activeSession, session)) _activeSession = null;
        SyncPausedDownloadState();
    }

    private static string FormatRemainingTime(double seconds)
    {
        if (seconds <= 0) return string.Empty;
        var ts = TimeSpan.FromSeconds(seconds);
        if (ts.TotalHours >= 1) return $"{(int)ts.TotalHours}h {ts.Minutes}m";
        if (ts.TotalMinutes >= 1) return $"{ts.Minutes}m {ts.Seconds}s";
        return $"{ts.Seconds}s";
    }

    internal async Task<(SpecialVersionConfig? Config, (string Title, string Message)? Error)> ResolveSpecialVersionConfigAsync(GameInfo game, string key, IStrings strings, CancellationToken ct = default)
    {
        Logs.InfoLogManager($"Fetching special version config for {game.GameId}.");
        var result = await _downloadService.FetchSpecialVersionConfigAsync(key, ct);

        if (result.Outcome != SpecialVersionConfigOutcome.Success)
            return (null, GetSpecialVersionConfigErrorMessage(result.Outcome, strings));

        var config = result.Config!;

        if (!IsValidSpecialVersionConfig(config))
        {
            Logs.ErrorLogManager($"Invalid special version config for {game.GameId}.");
            return (null, (strings.DownloadKeyNotFoundTitle, strings.DownloadKeyNotFoundMessage));
        }

        if (config.JuegoPrincipal != game.Id)
            return (null, (strings.DownloadKeyMismatchTitle, strings.DownloadKeyMismatchMessage));

        return (config, null);
    }

    internal static bool IsValidSpecialVersionConfig(SpecialVersionConfig config) => ArchivoFormatRegex.IsMatch(config.Archivo) &&
        InstalledGameIntegrity.IsValidSha256(config.Sha256) &&
        !string.IsNullOrWhiteSpace(config.Version);

    internal static (string Title, string Message)? GetSpecialVersionConfigErrorMessage(SpecialVersionConfigOutcome outcome, IStrings strings) => outcome switch
    {
        SpecialVersionConfigOutcome.NotFound => (strings.DownloadKeyNotFoundTitle, strings.DownloadKeyNotFoundMessage),
        SpecialVersionConfigOutcome.NetworkError or SpecialVersionConfigOutcome.InvalidResponse => (strings.DownloadErrorTitle, strings.DownloadErrorMessage),
        _ => null,
    };

    [RelayCommand]
    private void PauseDownload(string? gameId)
    {
        Logs.DebugLogManager($"Pausing download: {gameId ?? "active session"}.");
        var session = ResolveSession(gameId);
        session?.Cts?.Cancel();
    }

    [RelayCommand]
    private void CancelDownload(string? gameId)
    {
        var session = ResolveSession(gameId);
        if (session is null) return;

        var game = Games.FirstOrDefault(g => g.GameId == session.GameId);
        if (game is null) return;

        var strings = SettingsViewModel.Instance.Strings;
        var confirmed = ConfirmDownloadCancellation(game, cancellationToken => ShowConfirmDialog(
            strings.CancelDownloadConfirmTitle,
            strings.CancelDownloadConfirmMessage,
            CustomMessageBoxIcon.Information,
            cancellationToken));

        if (confirmed != true)
        {
            Logs.DebugLogManager($"Cancel download aborted by user for {session.GameId}.");
            return;
        }

        if (!_sessions.TryGetValue(session.GameId, out var current) || !ReferenceEquals(current, session)) return;

        if (session.Game.DownloadStatus == GameDownloadStatus.Paused)
        {
            Logs.InfoLogManager($"Cancelling paused download: {session.GameId}.");
            var wasActive = ReferenceEquals(_activeSession, session);
            CleanupDownloadFiles(session);
            ResetDownloadState(session);
            if (wasActive) _globalViewModel.IsDownloading = false;
            return;
        }

        session.IsCancelling = true;
        Logs.InfoLogManager($"Cancelling download: {session.GameId}.");
        session.Cts?.Cancel();
    }

    private DownloadSession? ResolveSession(string? gameId)
    {
        if (string.IsNullOrEmpty(gameId)) return _activeSession;
        return _sessions.TryGetValue(gameId, out var session) ? session : null;
    }

    internal static bool ConfirmDownloadCancellation(GameInfo game, Func<CancellationToken, bool?> show)
    {
        bool IsCancellable() => game.DownloadStatus is GameDownloadStatus.Downloading or GameDownloadStatus.Paused
            or GameDownloadStatus.VerifyingIntegrity or GameDownloadStatus.Extracting;
        if (!IsCancellable()) return false;

        using var dismissal = new CancellationTokenSource();
        void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(GameInfo.DownloadStatus) && !IsCancellable()) dismissal.Cancel();
        }

        game.PropertyChanged += OnPropertyChanged;
        try
        {
            return show(dismissal.Token) == true && !dismissal.IsCancellationRequested;
        }
        finally
        {
            game.PropertyChanged -= OnPropertyChanged;
        }
    }

    private static void CleanupDownloadFiles(DownloadSession session) => DownloadArtifacts.Delete(session.ZipPath);

    private sealed class DownloadSession
    {
        public required string GameId { get; init; }
        public required Guid GameGuid { get; init; }
        public required string GameName { get; init; }
        public required GameInfo Game { get; set; }
        public required GameDownloadArgs Args { get; init; }
        public SpecialVersionConfig? SpecialConfig { get; init; }
        public required string ExpectedHash { get; init; }
        public required string Url { get; init; }
        public required string ZipPath { get; init; }
        public required string ExtractDir { get; init; }
        public required bool IsUpdate { get; init; }
        public CancellationTokenSource? Cts { get; set; }
        public bool IsCancelling { get; set; }
    }
}
