using LostieLauncher.ViewModels;

namespace LostieLauncher.Tests.ViewModels;

public class GlobalViewModelTests
{
    [Fact]
    public void IsGameRunning_DefaultsToFalse_WhenNoGameWasLaunched()
    {
        var vm = new GlobalViewModel();

        vm.ActivePlaySessions.ShouldBe(0);
        vm.IsGameRunning.ShouldBeFalse();
    }

    [Fact]
    public void BeginPlaySession_MarksAGameAsRunning()
    {
        var vm = new GlobalViewModel();

        vm.BeginPlaySession();

        vm.ActivePlaySessions.ShouldBe(1);
        vm.IsGameRunning.ShouldBeTrue();
    }

    [Fact]
    public void EndPlaySession_AfterTheLastGameExits_ClearsIsGameRunning()
    {
        var vm = new GlobalViewModel();
        vm.BeginPlaySession();

        vm.EndPlaySession();

        vm.ActivePlaySessions.ShouldBe(0);
        vm.IsGameRunning.ShouldBeFalse();
    }

    [Fact]
    public void EndPlaySession_WithSeveralGamesOpen_KeepsIsGameRunningUntilTheLastOne()
    {
        var vm = new GlobalViewModel();
        vm.BeginPlaySession();
        vm.BeginPlaySession();

        vm.EndPlaySession();

        vm.ActivePlaySessions.ShouldBe(1);
        vm.IsGameRunning.ShouldBeTrue();
    }

    [Fact]
    public void PlaySessionChange_RaisesPropertyChangedForIsGameRunning()
    {
        var vm = new GlobalViewModel();
        using var recorder = new PropertyChangedRecorder(vm);

        vm.BeginPlaySession();

        recorder.WasRaised(nameof(GlobalViewModel.IsGameRunning)).ShouldBeTrue();
    }

    [Fact]
    public async Task PromptWhileIdle_WhenIdle_ReturnsThePromptAnswer()
    {
        var vm = new GlobalViewModel { IsMainWindowVisible = true };

        (await vm.PromptWhileIdleAsync(_ => true)).ShouldBeTrue();
        (await vm.PromptWhileIdleAsync(_ => false)).ShouldBeFalse();
    }

    [Fact]
    public async Task PromptWhileIdle_WhileDownloadingAndPlaying_WaitsForBothToEnd()
    {
        var prompts = 0;
        var vm = new GlobalViewModel { IsMainWindowVisible = true, IsDownloading = true };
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
        var vm = new GlobalViewModel { IsMainWindowVisible = true };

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
        var vm = new GlobalViewModel { IsMainWindowVisible = true };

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
