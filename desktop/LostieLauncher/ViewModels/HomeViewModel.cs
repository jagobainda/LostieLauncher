using CommunityToolkit.Mvvm.ComponentModel;
using LostieLauncher.Models;
using LostieLauncher.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace LostieLauncher.ViewModels;

public partial class HomeViewModel : ObservableObject, ILoadingViewModel, IDisposable
{
    private static readonly TimeSpan DefaultBackgroundRefreshInterval = TimeSpan.FromMinutes(2);
    private readonly IContentService _contentService;
    private readonly ITwitchLiveService _twitchLiveService;
    private readonly SettingsViewModel _settingsViewModel;
    private readonly SemaphoreSlim _refreshGate = new(1, 1);
    private readonly TimeSpan _backgroundRefreshInterval;
    private readonly CancellationTokenSource _backgroundRefreshCts = new();
    private bool _disposed;

    internal Task BackgroundRefreshTask { get; }
    public event Action? BackgroundRefreshCompleted;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(IsListVisible))]
    [NotifyPropertyChangedFor(nameof(IsNewsEmpty))]
    public partial ObservableCollection<NewsItem> News { get; set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(IsListVisible))]
    [NotifyPropertyChangedFor(nameof(IsNotificationsEmpty))]
    public partial ObservableCollection<NotificationItem> Notifications { get; set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(IsListVisible))]
    [NotifyPropertyChangedFor(nameof(IsNewsEmpty))]
    [NotifyPropertyChangedFor(nameof(IsNotificationsEmpty))]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOutOfDateWarningVisible))]
    public partial bool IsOfflineMode { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOutOfDateWarningVisible))]
    public partial bool IsContentStale { get; set; }

    [ObservableProperty]
    public partial bool IsTwitchLive { get; set; }

    public bool IsOutOfDateWarningVisible => IsContentStale && !IsOfflineMode;

    public bool IsEmpty => !IsLoading && News.Count == 0 && Notifications.Count == 0;
    public bool IsListVisible => !IsLoading && (News.Count > 0 || Notifications.Count > 0);
    public bool IsNewsEmpty => !IsLoading && News.Count == 0;
    public bool IsNotificationsEmpty => !IsLoading && Notifications.Count == 0;

    public HomeViewModel(IContentService contentService, ITwitchLiveService twitchLiveService, SettingsViewModel settingsViewModel)
        : this(contentService, twitchLiveService, settingsViewModel, DefaultBackgroundRefreshInterval)
    {
    }

    internal HomeViewModel(IContentService contentService, ITwitchLiveService twitchLiveService, SettingsViewModel settingsViewModel, TimeSpan backgroundRefreshInterval)
    {
        _contentService = contentService;
        _twitchLiveService = twitchLiveService;
        _settingsViewModel = settingsViewModel;
        _backgroundRefreshInterval = backgroundRefreshInterval;
        _settingsViewModel.PropertyChanged += OnSettingsPropertyChanged;
        _ = LoadHomeContentAsync();
        BackgroundRefreshTask = RefreshHomeContentPeriodicallyAsync(_backgroundRefreshCts.Token);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _settingsViewModel.PropertyChanged -= OnSettingsPropertyChanged;
        _backgroundRefreshCts.Cancel();
        _backgroundRefreshCts.Dispose();
        GC.SuppressFinalize(this);
    }

    private void OnSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.Language)) _ = LoadHomeContentAsync();
        else if (e.PropertyName == nameof(SettingsViewModel.HasSeenWelcome) && _settingsViewModel.HasSeenWelcome) _ = RefreshTwitchLiveAsync(_backgroundRefreshCts.Token);
    }

    public async Task RefreshAsync() => await LoadHomeContentAsync(forceRefresh: true);

    private async Task LoadHomeContentAsync(bool forceRefresh = false, bool showLoading = true, CancellationToken ct = default)
    {
        await _refreshGate.WaitAsync(ct);

        try
        {
            if (showLoading) IsLoading = true;

            var checkTwitch = _settingsViewModel.HasSeenWelcome;
            var twitchLive = checkTwitch ? _twitchLiveService.IsLiveAsync(ct) : Task.FromResult(false);
            var offlineMode = await _contentService.IsServerActionBlockedAsync(forceRefresh, ct);
            var content = await _contentService.GetHomeContentAsync(forceRefresh, ct);

            News = new ObservableCollection<NewsItem>(content.News);
            Notifications = new ObservableCollection<NotificationItem>(content.Notifications);
            IsOfflineMode = offlineMode;
            IsContentStale = content.IsStale;
            IsTwitchLive = await twitchLive;

            Logs.DebugLogManager($"Home content loaded: {content.News.Count} news, {content.Notifications.Count} notifications. Offline mode: {offlineMode}. Stale: {content.IsStale}. Twitch live: {(checkTwitch ? IsTwitchLive : "deferred")}.");
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }
        finally
        {
            if (showLoading) IsLoading = false;
            _refreshGate.Release();
        }
    }

    private async Task RefreshTwitchLiveAsync(CancellationToken ct)
    {
        try
        {
            await _refreshGate.WaitAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return;
        }

        try
        {
            if (!_settingsViewModel.HasSeenWelcome) return;

            IsTwitchLive = await _twitchLiveService.IsLiveAsync(ct);
            Logs.DebugLogManager($"Twitch live check completed after welcome. Twitch live: {IsTwitchLive}.");
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }
        finally
        {
            _refreshGate.Release();
        }
    }

    private async Task RefreshHomeContentPeriodicallyAsync(CancellationToken ct)
    {
        try
        {
            using var timer = new PeriodicTimer(_backgroundRefreshInterval);

            while (await timer.WaitForNextTickAsync(ct))
            {
                var wasOffline = IsOfflineMode;
                await LoadHomeContentAsync(forceRefresh: true, showLoading: false, ct);
                ct.ThrowIfCancellationRequested();
                if (!(wasOffline && !IsOfflineMode)) BackgroundRefreshCompleted?.Invoke();
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }
    }

}
