using LostieLauncher.Services;
using LostieLauncher.ViewModels;

namespace LostieLauncher.Tests.ViewModels;

public class GlobalViewModelTests
{
    [Fact]
    public void IsGameRunning_DefaultsToFalse_WhenNoGameWasLaunched()
    {
        var vm = new GlobalViewModel(new SynchronousUiDispatcher());

        vm.ActivePlaySessions.ShouldBe(0);
        vm.IsGameRunning.ShouldBeFalse();
    }

    [Fact]
    public void BeginPlaySession_MarksAGameAsRunning()
    {
        var vm = new GlobalViewModel(new SynchronousUiDispatcher());

        vm.BeginPlaySession();

        vm.ActivePlaySessions.ShouldBe(1);
        vm.IsGameRunning.ShouldBeTrue();
    }

    [Fact]
    public void EndPlaySession_AfterTheLastGameExits_ClearsIsGameRunning()
    {
        var vm = new GlobalViewModel(new SynchronousUiDispatcher());
        vm.BeginPlaySession();

        vm.EndPlaySession();

        vm.ActivePlaySessions.ShouldBe(0);
        vm.IsGameRunning.ShouldBeFalse();
    }

    [Fact]
    public void EndPlaySession_WithSeveralGamesOpen_KeepsIsGameRunningUntilTheLastOne()
    {
        var vm = new GlobalViewModel(new SynchronousUiDispatcher());
        vm.BeginPlaySession();
        vm.BeginPlaySession();

        vm.EndPlaySession();

        vm.ActivePlaySessions.ShouldBe(1);
        vm.IsGameRunning.ShouldBeTrue();
    }

    [Fact]
    public void PlaySessionChange_RaisesPropertyChangedForIsGameRunning()
    {
        var vm = new GlobalViewModel(new SynchronousUiDispatcher());
        using var recorder = new PropertyChangedRecorder(vm);

        vm.BeginPlaySession();

        recorder.WasRaised(nameof(GlobalViewModel.IsGameRunning)).ShouldBeTrue();
    }

    [Fact]
    public void PlaySessionChange_OffTheUiThread_RaisesIsGameRunningOnlyThroughTheUiDispatcher()
    {
        var dispatcher = Substitute.For<IUiDispatcher>();
        dispatcher.CheckAccess().Returns(false);
        Action? posted = null;
        dispatcher.Post(Arg.Do<Action>(action => posted = action));
        var vm = new GlobalViewModel(dispatcher);
        using var recorder = new PropertyChangedRecorder(vm);

        vm.BeginPlaySession();

        recorder.WasRaised(nameof(GlobalViewModel.IsGameRunning)).ShouldBeFalse();
        dispatcher.Received(1).Post(Arg.Any<Action>());

        posted.ShouldNotBeNull().Invoke();

        recorder.WasRaised(nameof(GlobalViewModel.IsGameRunning)).ShouldBeTrue();
    }

    [Fact]
    public async Task PromptWhileIdle_WhenIdle_ReturnsThePromptAnswer()
    {
        var vm = new GlobalViewModel(new SynchronousUiDispatcher()) { IsMainWindowVisible = true };

        (await vm.PromptWhileIdleAsync(_ => true)).ShouldBeTrue();
        (await vm.PromptWhileIdleAsync(_ => false)).ShouldBeFalse();
    }

    [Fact]
    public async Task PromptWhileIdle_WhileDownloadingAndPlaying_WaitsForBothToEnd()
    {
        var prompts = 0;
        var vm = new GlobalViewModel(new SynchronousUiDispatcher()) { IsMainWindowVisible = true, IsDownloading = true };
        vm.BeginPlaySession();

        var result = vm.PromptWhileIdleAsync(_ => ++prompts > 0);
        vm.IsDownloading = false;
        prompts.ShouldBe(0);
        vm.EndPlaySession();

        (await result).ShouldBeTrue();
        prompts.ShouldBe(1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PromptWhileIdle_WhenActivityStartsDuringThePrompt_CancelsItAndPromptsAgainLater(bool firstAnswer)
    {
        var tokens = new List<CancellationToken>();
        var vm = new GlobalViewModel(new SynchronousUiDispatcher()) { IsMainWindowVisible = true };

        var result = vm.PromptWhileIdleAsync(token =>
        {
            tokens.Add(token);
            if (tokens.Count > 1) return true;

            vm.IsDownloading = true;
            return firstAnswer;
        });

        result.IsCompleted.ShouldBeFalse();
        tokens.ShouldHaveSingleItem().IsCancellationRequested.ShouldBeTrue();

        vm.IsDownloading = false;

        (await result).ShouldBeTrue();
        tokens.Count.ShouldBe(2);
        tokens[1].IsCancellationRequested.ShouldBeFalse();
    }

    [Fact]
    public async Task PromptWhileIdle_WhenTheMainWindowIsHiddenDuringThePrompt_CancelsItAndPromptsAgainOnceVisible()
    {
        var tokens = new List<CancellationToken>();
        var vm = new GlobalViewModel(new SynchronousUiDispatcher()) { IsMainWindowVisible = true };

        var result = vm.PromptWhileIdleAsync(token =>
        {
            tokens.Add(token);
            if (tokens.Count == 1) vm.IsMainWindowVisible = false;
            return true;
        });

        result.IsCompleted.ShouldBeFalse();
        tokens.ShouldHaveSingleItem().IsCancellationRequested.ShouldBeTrue();

        vm.IsMainWindowVisible = true;

        (await result.WaitAsync(TimeSpan.FromSeconds(5))).ShouldBeTrue();
        tokens.Count.ShouldBe(2);
    }
}
