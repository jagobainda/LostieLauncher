using Avalonia.Controls;
using Avalonia.Threading;
using LostieLauncher.ViewModels;

namespace LostieLauncher.Tests;

[Collection(AvaloniaCollection.Name)]
public class AppTests(AvaloniaApplicationFixture fixture)
{
    [Fact]
    public Task TrackMainWindowVisibility_FollowsTheWindowWhileItIsLoadedAndVisible() => fixture.Dispatch(() =>
    {
        var window = new Window();
        var global = new GlobalViewModel(new SynchronousUiDispatcher());
        App.TrackMainWindowVisibility(window, global);
        Dispatcher.UIThread.RunJobs();
        var beforeShowing = global.IsMainWindowVisible;

        window.Show();
        Dispatcher.UIThread.RunJobs();
        var shown = global.IsMainWindowVisible;
        window.WindowState = WindowState.Minimized;
        var minimized = global.IsMainWindowVisible;
        window.Hide();
        var hidden = global.IsMainWindowVisible;
        window.Show();
        var restored = global.IsMainWindowVisible;
        window.Close();

        (beforeShowing, shown, minimized, hidden, restored).ShouldBe((false, true, true, false, true));
        global.IsMainWindowVisible.ShouldBeFalse();
    });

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
