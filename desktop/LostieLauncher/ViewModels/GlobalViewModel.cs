using CommunityToolkit.Mvvm.ComponentModel;
using LostieLauncher.Models;
using LostieLauncher.Services;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Threading;

namespace LostieLauncher.ViewModels;

public partial class GlobalViewModel : ObservableObject, ILauncherActivity
{
    internal const string GameExecutableName = "Game.exe";

    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private readonly ConcurrentDictionary<string, Process> _runningGames = new(StringComparer.OrdinalIgnoreCase);

    private int _activePlaySessions;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasActiveOrPausedDownloads))]
    public partial bool IsDownloading { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasActiveOrPausedDownloads))]
    public partial bool HasPausedDownloads { get; set; }

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [ObservableProperty]
    public partial bool IsMainWindowVisible { get; set; }

    public bool HasActiveOrPausedDownloads => IsDownloading || HasPausedDownloads;

    internal int ActivePlaySessions => Volatile.Read(ref _activePlaySessions);

    public bool IsGameRunning => ActivePlaySessions > 0;

    private bool CanPrompt => IsMainWindowVisible && !IsDownloading && !IsGameRunning;

    public async Task<bool> PromptWhileIdleAsync(Func<CancellationToken, bool> prompt)
    {
        while (true)
        {
            await WaitUntilIdleAsync().ConfigureAwait(false);

            var interruption = new CancellationTokenSource();
            void OnActivityChanged(object? sender, PropertyChangedEventArgs e)
            {
                if (!CanPrompt) interruption.Cancel();
            }

            PropertyChanged += OnActivityChanged;
            try
            {
                if (!CanPrompt) continue;

                var accepted = prompt(interruption.Token);
                if (!interruption.IsCancellationRequested) return accepted;
            }
            finally
            {
                PropertyChanged -= OnActivityChanged;
            }
        }
    }

    private async Task WaitUntilIdleAsync()
    {
        var idle = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnActivityChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (CanPrompt) idle.TrySetResult();
        }

        PropertyChanged += OnActivityChanged;
        try
        {
            if (!CanPrompt) await idle.Task.ConfigureAwait(false);
        }
        finally
        {
            PropertyChanged -= OnActivityChanged;
        }
    }

    public void BeginPlaySession()
    {
        Interlocked.Increment(ref _activePlaySessions);
        RaisePlaySessionsChanged();
    }

    public void EndPlaySession()
    {
        Interlocked.Decrement(ref _activePlaySessions);
        RaisePlaySessionsChanged();
    }

    internal void TrackRunningGame(string gameName, Process process) => _runningGames[gameName] = process;

    internal void UntrackRunningGame(string gameName, Process process) =>
        ((ICollection<KeyValuePair<string, Process>>)_runningGames).Remove(new KeyValuePair<string, Process>(gameName, process));

    internal GameRunningSignal GetRunningSignal(string gameName, IContentService contentService)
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

        return FileLockProbe.IsLockedByAnotherProcess(SafeGetGameExecutablePath(contentService, gameName))
            ? GameRunningSignal.ExecutableLocked
            : GameRunningSignal.NotRunning;
    }

    internal bool CanModifyInstalledGame(
        string gameName,
        IContentService contentService,
        bool isSpecialVersionSwitch,
        bool confirmExecutableLock,
        Action<string, string> showError,
        Func<string, string, bool?> showConfirm)
    {
        var signal = GetRunningSignal(gameName, contentService);
        var strings = SettingsViewModel.Instance.Strings;
        var action = isSpecialVersionSwitch ? "Special version switch" : "Update";

        if (signal == GameRunningSignal.TrackedProcess)
        {
            Logs.InfoLogManager($"{action} refused, the launcher is still tracking a live process for: {gameName}.");
            var message = isSpecialVersionSwitch ? strings.SwitchSpecialVersionGameRunningMessage : strings.UpdateGameRunningMessage;
            showError(strings.UninstallGameRunningTitle, string.Format(message, gameName));
            return false;
        }

        if (signal == GameRunningSignal.ExecutableLocked && confirmExecutableLock)
        {
            Logs.InfoLogManager($"The executable of '{gameName}' is held open by another process; warning the user before {action.ToLowerInvariant()}.");
            var message = isSpecialVersionSwitch ? strings.SwitchSpecialVersionMaybeRunningMessage : strings.UpdateMaybeRunningMessage;
            if (showConfirm(strings.UninstallGameRunningTitle, string.Format(message, gameName)) != true)
            {
                Logs.DebugLogManager($"{action} cancelled by user due to locked executable: {gameName}.");
                return false;
            }
        }

        return true;
    }

    private static string? SafeGetGameExecutablePath(IContentService contentService, string gameName)
    {
        try
        {
            return Path.Combine(contentService.GetGameDirectory(gameName), GameExecutableName);
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
            return null;
        }
    }

    private void RaisePlaySessionsChanged()
    {
        if (_dispatcher.CheckAccess())
        {
            RaisePlaySessionsChangedCore();
            return;
        }

        _dispatcher.BeginInvoke(RaisePlaySessionsChangedCore);
    }

    private void RaisePlaySessionsChangedCore()
    {
        OnPropertyChanged(nameof(ActivePlaySessions));
        OnPropertyChanged(nameof(IsGameRunning));
    }
}
