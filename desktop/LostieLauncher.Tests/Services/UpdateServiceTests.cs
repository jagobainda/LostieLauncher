using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.ViewModels;

namespace LostieLauncher.Tests.Services;

public class UpdateServiceTests
{
    private readonly IUpdateGateway _gateway = Substitute.For<IUpdateGateway>();
    private readonly IUpdateNotifier _notifier = Substitute.For<IUpdateNotifier>();

    private readonly IMinimumVersionService _minimumVersionService = Substitute.For<IMinimumVersionService>();
    private readonly GlobalViewModel _activity = new(new SynchronousUiDispatcher()) { IsMainWindowVisible = true };

    private UpdateService CreateSut() => new(_gateway, _notifier, _minimumVersionService, _activity);

    private IUpdatePackage StubUpdate(string version = "1.2.3", string? installedVersion = "1.0.0")
    {
        var update = Substitute.For<IUpdatePackage>();
        update.Version.Returns(version);
        update.InstalledVersion.Returns(installedVersion);
        update.DownloadAsync().Returns(Task.CompletedTask);
        return update;
    }

    [Fact]
    public void Constructor_NullGateway_Throws() => Should.Throw<ArgumentNullException>(() => new UpdateService(null!, _notifier, _minimumVersionService, _activity));

    [Fact]
    public void Constructor_NullNotifier_Throws() => Should.Throw<ArgumentNullException>(() => new UpdateService(_gateway, null!, _minimumVersionService, _activity));

    [Fact]
    public void Constructor_NullMinimumVersionService_Throws() => Should.Throw<ArgumentNullException>(() => new UpdateService(_gateway, _notifier, null!, _activity));

    [Fact]
    public void Constructor_NullActivity_Throws() => Should.Throw<ArgumentNullException>(() => new UpdateService(_gateway, _notifier, _minimumVersionService, null!));

    [Fact]
    public async Task CheckForUpdates_WhenUpToDateAndNotifyRequested_NotifiesUpToDate()
    {
        _gateway.CheckForUpdatesAsync().Returns((IUpdatePackage?)null);
        var sut = CreateSut();

        await sut.CheckForUpdatesAsync(notifyWhenUpToDate: true);

        _notifier.Received(1).NotifyUpToDate();
        _notifier.DidNotReceive().NotifyCheckFailed();
    }

    [Fact]
    public async Task CheckForUpdates_WhenUpToDateAndNotifyNotRequested_StaysSilent()
    {
        _gateway.CheckForUpdatesAsync().Returns((IUpdatePackage?)null);
        var sut = CreateSut();

        await sut.CheckForUpdatesAsync(notifyWhenUpToDate: false);

        _notifier.DidNotReceive().NotifyUpToDate();
    }

    [Fact]
    public async Task CheckForUpdates_WhenCheckThrowsAndNotifyRequested_NotifiesFailure()
    {
        _gateway.CheckForUpdatesAsync().Returns<IUpdatePackage?>(_ => throw new InvalidOperationException("boom"));
        var sut = CreateSut();

        await sut.CheckForUpdatesAsync(notifyWhenUpToDate: true);

        _notifier.Received(1).NotifyCheckFailed();
        _notifier.DidNotReceive().NotifyUpToDate();
    }

    [Fact]
    public async Task CheckForUpdates_WhenCheckThrowsAndNotifyNotRequested_StaysSilent()
    {
        _gateway.CheckForUpdatesAsync().Returns<IUpdatePackage?>(_ => throw new InvalidOperationException("boom"));
        var sut = CreateSut();

        await sut.CheckForUpdatesAsync(notifyWhenUpToDate: false);

        _notifier.DidNotReceive().NotifyCheckFailed();
    }

    [Fact]
    public async Task CheckForUpdates_WhenDownloadThrowsAndNotifyRequested_NotifiesFailure()
    {
        var update = StubUpdate();
        update.DownloadAsync().Returns(Task.FromException(new IOException("disk full")));
        _gateway.CheckForUpdatesAsync().Returns(update);
        var sut = CreateSut();

        await sut.CheckForUpdatesAsync(notifyWhenUpToDate: true);

        _notifier.Received(1).NotifyCheckFailed();
        update.DidNotReceive().ApplyAndRestart();
    }

    [Fact]
    public async Task CheckForUpdates_WhenUpdateAvailableAndUserAccepts_DownloadsAndApplies()
    {
        var update = StubUpdate("2.0.0");
        _gateway.CheckForUpdatesAsync().Returns(update);
        _notifier.PromptApply("2.0.0").Returns(true);
        var sut = CreateSut();

        await sut.CheckForUpdatesAsync(notifyWhenUpToDate: true);

        await update.Received(1).DownloadAsync();
        update.Received(1).ApplyAndRestart();
        _notifier.DidNotReceive().NotifyUpToDate();
        _notifier.DidNotReceive().NotifyCheckFailed();
    }

    [Fact]
    public async Task CheckForUpdates_WhenUpdateAvailableAndUserDeclines_DownloadsButDoesNotApply()
    {
        var update = StubUpdate("2.0.0");
        _gateway.CheckForUpdatesAsync().Returns(update);
        _notifier.PromptApply("2.0.0").Returns(false);
        var sut = CreateSut();

        await sut.CheckForUpdatesAsync(notifyWhenUpToDate: true);

        await update.Received(1).DownloadAsync();
        update.DidNotReceive().ApplyAndRestart();
    }

    [Fact]
    public async Task CheckForUpdates_WhenUpToDate_DoesNotRequestMinimumVersion()
    {
        _gateway.CheckForUpdatesAsync().Returns((IUpdatePackage?)null);
        var sut = CreateSut();

        await sut.CheckForUpdatesAsync(notifyWhenUpToDate: false);

        await _minimumVersionService.DidNotReceive().GetMinimumVersionAsync();
    }

    [Fact]
    public async Task CheckForUpdates_WhenRequiredUpdateIsAccepted_AppliesWithoutOfferingToDecline()
    {
        var update = StubUpdate("2.0.0");
        _gateway.CheckForUpdatesAsync().Returns(update);
        _minimumVersionService.GetMinimumVersionAsync().Returns("2.0.0");
        _notifier.PromptRequired("2.0.0", Arg.Invoke(), Arg.Any<CancellationToken>()).Returns(true);
        var sut = CreateSut();

        await sut.CheckForUpdatesAsync(notifyWhenUpToDate: false);

        await update.Received(1).DownloadAsync();
        update.Received(1).ApplyAndRestart();
        _notifier.DidNotReceive().PromptApply(Arg.Any<string>());
    }

    [Fact]
    public async Task CheckForUpdates_WhenRequiredPromptClosesWithoutAcceptance_DoesNotApply()
    {
        var update = StubUpdate("2.0.0");
        _gateway.CheckForUpdatesAsync().Returns(update);
        _minimumVersionService.GetMinimumVersionAsync().Returns("2.0.0");
        _notifier.PromptRequired("2.0.0", Arg.Any<Action>(), Arg.Any<CancellationToken>()).Returns(false);
        var sut = CreateSut();

        await sut.CheckForUpdatesAsync(notifyWhenUpToDate: false);

        _notifier.Received(1).PromptRequired("2.0.0", Arg.Any<Action>(), Arg.Any<CancellationToken>());
        update.DidNotReceive().ApplyAndRestart();
    }

    [Theory]
    [InlineData("1.0.0", null)]
    [InlineData("1.0.0", "1.0.0")]
    [InlineData("1.0.0", "invalid")]
    [InlineData("1.0.0", "3.0.0")]
    [InlineData(null, "2.0.0")]
    public async Task CheckForUpdates_WhenUpdateIsNotRequired_OffersTheOptionalPrompt(string? installedVersion, string? minimumVersion)
    {
        var update = StubUpdate("2.0.0", installedVersion);
        _gateway.CheckForUpdatesAsync().Returns(update);
        _minimumVersionService.GetMinimumVersionAsync().Returns(minimumVersion);
        var sut = CreateSut();

        await sut.CheckForUpdatesAsync(notifyWhenUpToDate: false);

        _notifier.Received(1).PromptApply("2.0.0");
        _notifier.DidNotReceive().PromptRequired(Arg.Any<string>(), Arg.Any<Action>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CheckForUpdates_WhenRequiredUpdateDownloadFails_DoesNotPrompt()
    {
        var update = StubUpdate("2.0.0");
        update.DownloadAsync().Returns(Task.FromException(new IOException("disk full")));
        _gateway.CheckForUpdatesAsync().Returns(update);
        _minimumVersionService.GetMinimumVersionAsync().Returns("2.0.0");
        var sut = CreateSut();

        await sut.CheckForUpdatesAsync(notifyWhenUpToDate: false);

        _notifier.DidNotReceive().PromptRequired(Arg.Any<string>(), Arg.Any<Action>(), Arg.Any<CancellationToken>());
        update.DidNotReceive().ApplyAndRestart();
    }

    [Fact]
    public async Task CheckForUpdates_WhenRequiredDuringADownload_HoldsLaterChecksAndPromptsAfterItEnds()
    {
        var update = StubUpdate("2.0.0");
        _gateway.CheckForUpdatesAsync().Returns(update);
        _minimumVersionService.GetMinimumVersionAsync().Returns("2.0.0", (string?)null);
        _notifier.PromptRequired("2.0.0", Arg.Invoke(), Arg.Any<CancellationToken>()).Returns(true);
        _activity.IsDownloading = true;
        var sut = CreateSut();

        var first = sut.CheckForUpdatesAsync(notifyWhenUpToDate: false);
        var second = sut.CheckForUpdatesAsync(notifyWhenUpToDate: true);

        first.IsCompleted.ShouldBeFalse();
        second.IsCompleted.ShouldBeFalse();
        await _gateway.Received(1).CheckForUpdatesAsync();
        _notifier.DidNotReceive().PromptApply(Arg.Any<string>());
        _notifier.DidNotReceive().PromptRequired(Arg.Any<string>(), Arg.Any<Action>(), Arg.Any<CancellationToken>());

        _activity.IsDownloading = false;
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5));

        _notifier.Received(1).PromptRequired("2.0.0", Arg.Any<Action>(), Arg.Any<CancellationToken>());
        update.Received(1).ApplyAndRestart();
    }

    [Fact]
    public async Task CheckForUpdates_WhenRequiredWhileTheMainWindowIsHidden_PromptsAfterItOpens()
    {
        var update = StubUpdate("2.0.0");
        _gateway.CheckForUpdatesAsync().Returns(update);
        _minimumVersionService.GetMinimumVersionAsync().Returns("2.0.0");
        _notifier.PromptRequired("2.0.0", Arg.Invoke(), Arg.Any<CancellationToken>()).Returns(true);
        _activity.IsMainWindowVisible = false;
        var sut = CreateSut();

        var check = sut.CheckForUpdatesAsync(notifyWhenUpToDate: false);

        check.IsCompleted.ShouldBeFalse();
        _notifier.DidNotReceive().PromptRequired(Arg.Any<string>(), Arg.Any<Action>(), Arg.Any<CancellationToken>());

        _activity.IsMainWindowVisible = true;
        await check.WaitAsync(TimeSpan.FromSeconds(5));

        update.Received(1).ApplyAndRestart();
    }

    [Fact]
    public async Task CheckForUpdates_WhenADownloadStartsWhileAccepting_AppliesOnlyAfterPromptingAgain()
    {
        var prompts = 0;
        var update = StubUpdate("2.0.0");
        _gateway.CheckForUpdatesAsync().Returns(update);
        _minimumVersionService.GetMinimumVersionAsync().Returns("2.0.0");
        _notifier.PromptRequired("2.0.0", Arg.Any<Action>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            if (++prompts == 1) _activity.IsDownloading = true;
            call.Arg<Action>()();
            return true;
        });
        var sut = CreateSut();

        var check = sut.CheckForUpdatesAsync(notifyWhenUpToDate: false);

        check.IsCompleted.ShouldBeFalse();
        update.DidNotReceive().ApplyAndRestart();

        _activity.IsDownloading = false;
        await check.WaitAsync(TimeSpan.FromSeconds(5));

        prompts.ShouldBe(2);
        update.Received(1).ApplyAndRestart();
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, """{ "minimumVersion": "2.0.0" }""", true)]
    [InlineData(HttpStatusCode.OK, """{ "minimumVersion": "3.0.0" }""", false)]
    [InlineData(HttpStatusCode.OK, "not json", false)]
    [InlineData(HttpStatusCode.NotFound, "", false)]
    public async Task CheckForUpdates_FromHttpResponse_SelectsThePrompt(HttpStatusCode statusCode, string json, bool isRequired)
    {
        var httpClientFactory = new HttpClientFactoryStub();
        httpClientFactory.HandlerFor("Content").RespondWithJson("minimum-version.json", json, statusCode);
        var minimumVersionService = new MinimumVersionService(httpClientFactory, new UpdateOptions("https://example.test/", "https://example.test/minimum-version.json"));
        var update = StubUpdate("2.0.0");
        _gateway.CheckForUpdatesAsync().Returns(update);
        var sut = new UpdateService(_gateway, _notifier, minimumVersionService, _activity);

        await sut.CheckForUpdatesAsync(notifyWhenUpToDate: false);

        _notifier.Received(isRequired ? 1 : 0).PromptRequired("2.0.0", Arg.Any<Action>(), Arg.Any<CancellationToken>());
        _notifier.Received(isRequired ? 0 : 1).PromptApply("2.0.0");
    }

    [Fact]
    public void NotifyDownloadInProgress_DelegatesToNotifier()
    {
        var sut = CreateSut();

        sut.NotifyDownloadInProgress();

        _notifier.Received(1).NotifyDownloadInProgress();
    }
}
