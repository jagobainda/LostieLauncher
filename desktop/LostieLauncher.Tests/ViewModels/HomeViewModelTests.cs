using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.ViewModels;
using System.Collections.ObjectModel;

namespace LostieLauncher.Tests.ViewModels;

[Collection(AvaloniaCollection.Name)]
public class HomeViewModelTests : IAsyncDisposable
{
    private readonly IContentService _contentService = Substitute.For<IContentService>();
    private readonly ITwitchLiveService _twitchLiveService = Substitute.For<ITwitchLiveService>();
    private readonly List<HomeViewModel> _created = [];

    public HomeViewModelTests(AvaloniaApplicationFixture _)
    {
        _contentService.GetHomeContentAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(new HomeContent());
        _contentService.IsServerActionBlockedAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(false);
    }

    private HomeViewModel CreateSut(
        out SettingsViewModel settings,
        bool hasSeenWelcome = true,
        TimeSpan? backgroundRefreshInterval = null)
    {
        settings = TestData.SettingsViewModel(new AppSettings { HasSeenWelcome = hasSeenWelcome });
        var vm = backgroundRefreshInterval is { } interval
            ? new HomeViewModel(_contentService, _twitchLiveService, settings, interval)
            : new HomeViewModel(_contentService, _twitchLiveService, settings);
        _created.Add(vm);
        return vm;
    }

    private HomeViewModel CreateSut(bool hasSeenWelcome = true, TimeSpan? backgroundRefreshInterval = null) =>
        CreateSut(out _, hasSeenWelcome, backgroundRefreshInterval);

    public async ValueTask DisposeAsync()
    {
        foreach (var vm in _created)
        {
            vm.Dispose();
            await vm.BackgroundRefreshTask.WaitAsync(TimeSpan.FromSeconds(5));
        }

        GC.SuppressFinalize(this);
    }

    private static HomeContent SampleContent() => new()
    {
        News = [new NewsItem { Id = Guid.NewGuid(), Title = "N1" }],
        Notifications = [new NotificationItem { Id = Guid.NewGuid(), Title = "Note" }]
    };

    [Fact]
    public async Task Constructor_KicksOffInitialLoad_PopulatingNewsAndNotifications()
    {
        _contentService.GetHomeContentAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(SampleContent());

        var vm = CreateSut();
        await vm.RefreshAsync();

        vm.News.Count.ShouldBe(1);
        vm.Notifications.Count.ShouldBe(1);
        vm.IsLoading.ShouldBeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RefreshAsync_PropagatesTwitchLiveStatus(bool isLive)
    {
        _twitchLiveService.IsLiveAsync().Returns(isLive);
        var vm = CreateSut();

        await vm.RefreshAsync();

        vm.IsTwitchLive.ShouldBe(isLive);
    }

    [Fact]
    public async Task Constructor_PropagatesOfflineMode_FromContentService()
    {
        _contentService.IsServerActionBlockedAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(true);

        var vm = CreateSut();
        await vm.RefreshAsync();

        vm.IsOfflineMode.ShouldBeTrue();
    }

    [Fact]
    public async Task RefreshAsync_RequestsForcedRefresh_FromContentService()
    {
        _contentService.GetHomeContentAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(SampleContent());
        var vm = CreateSut();
        await vm.RefreshAsync();
        _contentService.ClearReceivedCalls();

        await vm.RefreshAsync();

        await _contentService.Received(1).GetHomeContentAsync(true, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SettingsLanguageChange_TriggersAdditionalLoadHomeContent()
    {
        var vm = CreateSut(out var settings);
        await vm.RefreshAsync();
        var before = _contentService.ReceivedCalls().Count(c => c.GetMethodInfo().Name == nameof(IContentService.GetHomeContentAsync));

        settings.Language = AppLanguage.Eng;
        await vm.RefreshAsync();

        var after = _contentService.ReceivedCalls().Count(c => c.GetMethodInfo().Name == nameof(IContentService.GetHomeContentAsync));
        (after - before).ShouldBeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public async Task IsEmpty_WhenNoNewsOrNotificationsAndNotLoading_ReturnsTrue()
    {
        var vm = CreateSut();
        await vm.RefreshAsync();

        var empty = vm.IsEmpty;

        empty.ShouldBeTrue();
        vm.IsListVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task IsListVisible_WhenContentArrived_ReturnsTrueAndIsEmptyIsFalse()
    {
        _contentService.GetHomeContentAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(SampleContent());
        var vm = CreateSut();
        await vm.RefreshAsync();

        vm.IsListVisible.ShouldBeTrue();
        vm.IsEmpty.ShouldBeFalse();
    }

    [Fact]
    public void News_WhenReplaced_RaisesPropertyChangedForDerivedFlags()
    {
        var vm = CreateSut();
        using var recorder = new PropertyChangedRecorder(vm);

        vm.News = new ObservableCollection<NewsItem> { new() { Title = "x" } };

        recorder.WasRaised(nameof(HomeViewModel.News)).ShouldBeTrue();
        recorder.WasRaised(nameof(HomeViewModel.IsEmpty)).ShouldBeTrue();
        recorder.WasRaised(nameof(HomeViewModel.IsListVisible)).ShouldBeTrue();
        recorder.WasRaised(nameof(HomeViewModel.IsNewsEmpty)).ShouldBeTrue();
    }

    [Fact]
    public async Task Dispose_StopsTheBackgroundRefreshLoop()
    {
        var vm = CreateSut();

        vm.Dispose();

        await vm.BackgroundRefreshTask.WaitAsync(TimeSpan.FromSeconds(5));
        vm.BackgroundRefreshTask.IsCompletedSuccessfully.ShouldBeTrue();
    }

    [Fact]
    public async Task BackgroundLoop_PerformsForcedRefresh_AndStopsOnDispose()
    {
        var ticked = new TaskCompletionSource();
        _contentService.When(c => c.GetHomeContentAsync(true, Arg.Any<CancellationToken>())).Do(_ => ticked.TrySetResult());
        var vm = CreateSut(backgroundRefreshInterval: TimeSpan.FromMilliseconds(20));

        await ticked.Task.WaitAsync(TimeSpan.FromSeconds(5));

        vm.Dispose();
        await vm.BackgroundRefreshTask.WaitAsync(TimeSpan.FromSeconds(5));
        vm.BackgroundRefreshTask.IsCompletedSuccessfully.ShouldBeTrue();
    }

    [Fact]
    public async Task BackgroundRefresh_PassesItsLifetimeTokenToHomeMaintenanceAndTwitchRequests()
    {
        var tokens = new List<CancellationToken>();
        var backgroundRequestReachedHome = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _contentService.IsServerActionBlockedAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(ci =>
        {
            var ct = ci.ArgAt<CancellationToken>(1);
            if (ct.CanBeCanceled) tokens.Add(ct);
            return false;
        });
        _contentService.GetHomeContentAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(ci =>
        {
            var ct = ci.ArgAt<CancellationToken>(1);
            if (ct.CanBeCanceled)
            {
                tokens.Add(ct);
                backgroundRequestReachedHome.TrySetResult();
            }
            return new HomeContent();
        });
        _twitchLiveService.IsLiveAsync(Arg.Any<CancellationToken>()).Returns(ci =>
        {
            var ct = ci.Arg<CancellationToken>();
            if (ct.CanBeCanceled) tokens.Add(ct);
            return false;
        });
        var vm = CreateSut(backgroundRefreshInterval: TimeSpan.FromMilliseconds(20));
        await backgroundRequestReachedHome.Task.WaitAsync(TimeSpan.FromSeconds(5));

        vm.Dispose();
        await vm.BackgroundRefreshTask.WaitAsync(TimeSpan.FromSeconds(5));

        tokens.Count.ShouldBe(3);
        tokens.ShouldAllBe(ct => ct.IsCancellationRequested);
        tokens.Distinct().Count().ShouldBe(1);
    }

    [Fact]
    public async Task Dispose_StopsRespondingToSettingsLanguageChanges()
    {
        var vm = CreateSut(out var settings);
        await vm.RefreshAsync();
        vm.Dispose();
        _contentService.ClearReceivedCalls();

        settings.Language = AppLanguage.Eng;
        await vm.RefreshAsync();

        var loads = _contentService.ReceivedCalls().Count(c => c.GetMethodInfo().Name == nameof(IContentService.GetHomeContentAsync));
        loads.ShouldBe(1);
    }

    [Fact]
    public async Task LoadHomeContent_WhenTheServiceReportsStaleContent_RaisesTheOutOfDateWarning()
    {
        var stale = SampleContent();
        stale.IsStale = true;
        _contentService.GetHomeContentAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(stale);

        var vm = CreateSut();
        await vm.RefreshAsync();

        vm.News.Count.ShouldBe(1);
        vm.IsContentStale.ShouldBeTrue();
        vm.IsOutOfDateWarningVisible.ShouldBeTrue();
    }

    [Fact]
    public async Task LoadHomeContent_WhenTheServerIsUnderMaintenance_ShowsOnlyTheOfflineBanner()
    {
        var stale = SampleContent();
        stale.IsStale = true;
        _contentService.GetHomeContentAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(stale);
        _contentService.IsServerActionBlockedAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(true);

        var vm = CreateSut();
        await vm.RefreshAsync();

        vm.IsOfflineMode.ShouldBeTrue();
        vm.IsContentStale.ShouldBeTrue();
        vm.IsOutOfDateWarningVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task LoadHomeContent_WhenAFailedRefreshIsFollowedByAGoodOne_ClearsTheWarning()
    {
        var stale = SampleContent();
        stale.IsStale = true;
        _contentService.GetHomeContentAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(stale);
        var vm = CreateSut();
        await vm.RefreshAsync();
        vm.IsContentStale.ShouldBeTrue();

        _contentService.GetHomeContentAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(SampleContent());
        await vm.RefreshAsync();

        vm.IsContentStale.ShouldBeFalse();
        vm.IsOutOfDateWarningVisible.ShouldBeFalse();
    }

    [Fact]
    public void Dispose_WhenCalledTwice_DoesNotThrow()
    {
        var vm = CreateSut();
        vm.Dispose();

        var act = vm.Dispose;

        Should.NotThrow(act);
    }

    [Fact]
    public async Task LoadHomeContent_BeforeWelcomeSeen_SkipsTwitchLiveCheck()
    {
        _contentService.GetHomeContentAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(SampleContent());
        _twitchLiveService.IsLiveAsync(Arg.Any<CancellationToken>()).Returns(true);
        var vm = CreateSut(hasSeenWelcome: false);

        await vm.RefreshAsync();

        await _twitchLiveService.DidNotReceive().IsLiveAsync(Arg.Any<CancellationToken>());
        vm.IsTwitchLive.ShouldBeFalse();
        vm.News.Count.ShouldBe(1);
    }

    [Fact]
    public async Task BackgroundLoop_BeforeWelcomeSeen_SkipsTwitchLiveCheck()
    {
        var ticked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _contentService.When(c => c.GetHomeContentAsync(true, Arg.Any<CancellationToken>())).Do(_ => ticked.TrySetResult());
        var vm = CreateSut(hasSeenWelcome: false, backgroundRefreshInterval: TimeSpan.FromMilliseconds(20));

        await ticked.Task.WaitAsync(TimeSpan.FromSeconds(5));
        vm.Dispose();
        await vm.BackgroundRefreshTask.WaitAsync(TimeSpan.FromSeconds(5));

        await _twitchLiveService.DidNotReceive().IsLiveAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MarkWelcomeSeen_AfterInitialLoad_RunsTwitchLiveCheckAndUpdatesState()
    {
        var twitchCalled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _twitchLiveService.IsLiveAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            twitchCalled.TrySetResult();
            return true;
        });
        var vm = CreateSut(out var settings, hasSeenWelcome: false);
        await vm.RefreshAsync();
        await _twitchLiveService.DidNotReceive().IsLiveAsync(Arg.Any<CancellationToken>());

        var liveUpdated = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(HomeViewModel.IsTwitchLive)) liveUpdated.TrySetResult();
        };

        settings.MarkWelcomeSeen();
        await twitchCalled.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await liveUpdated.Task.WaitAsync(TimeSpan.FromSeconds(5));

        vm.IsTwitchLive.ShouldBeTrue();
        await _twitchLiveService.Received(1).IsLiveAsync(Arg.Any<CancellationToken>());
    }
}
