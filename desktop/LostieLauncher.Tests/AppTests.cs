namespace LostieLauncher.Tests;

public class AppTests
{
    [Fact]
    public void CompleteWelcomeIfNeeded_WhenNotYetSeen_ShowsWelcomeBeforeMarkingSeen()
    {
        var steps = new List<string>();

        App.CompleteWelcomeIfNeeded(
            hasSeenWelcome: false,
            showWelcome: () => steps.Add("show"),
            markWelcomeSeen: () => steps.Add("mark"));

        steps.ShouldBe(["show", "mark"]);
    }

    [Fact]
    public void CompleteWelcomeIfNeeded_WhenShowThrows_DoesNotMarkWelcomeSeen()
    {
        var marked = false;

        Should.Throw<InvalidOperationException>(() => App.CompleteWelcomeIfNeeded(
            hasSeenWelcome: false,
            showWelcome: () => throw new InvalidOperationException("interrupted"),
            markWelcomeSeen: () => marked = true));

        marked.ShouldBeFalse();
    }

    [Fact]
    public void CompleteWelcomeIfNeeded_WhenAlreadySeen_DoesNotShowOrMarkWelcome()
    {
        var shown = false;
        var marked = false;

        App.CompleteWelcomeIfNeeded(
            hasSeenWelcome: true,
            showWelcome: () => shown = true,
            markWelcomeSeen: () => marked = true);

        shown.ShouldBeFalse();
        marked.ShouldBeFalse();
    }
}
