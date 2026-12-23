using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using LostieLauncher.Services;
using LostieLauncher.ViewModels;
using LostieLauncher.Views.Dialogs;

namespace LostieLauncher.Tests.Services;

[Collection(AvaloniaCollection.Name)]
public class UpdateNotifierTests(AvaloniaApplicationFixture fixture)
{
    [Theory]
    [InlineData("hide")]
    [InlineData("download")]
    [InlineData("game")]
    public Task PromptRequired_WhenTheLauncherStopsBeingIdle_ClosesAndReturnsUntilItIsAccepted(string activity) => fixture.Session.Dispatch(async () =>
    {
        TestData.SettingsViewModel();
        var dialogs = new List<CustomMessageBox>();
        var closedByActivity = false;
        var acceptedOnTheUiThread = false;
        var dispatcher = new AvaloniaUiDispatcher();
        var global = new GlobalViewModel(dispatcher);
        var notifier = new UpdateNotifier(dispatcher);
        var window = new Window();
        App.TrackMainWindowVisibility(window, global);
        using var subscription = Window.WindowOpenedEvent.AddClassHandler<CustomMessageBox>((dialog, _) =>
        {
            dialogs.Add(dialog);
            Dispatcher.UIThread.Post(() => Answer(dialog));
        });
        window.Show();

        var accepted = await Task.Run(() => global.PromptWhileIdleAsync(token => notifier.PromptRequired("1.2.3", () => acceptedOnTheUiThread = Dispatcher.UIThread.CheckAccess(), token)));

        window.Close();
        (accepted, acceptedOnTheUiThread, closedByActivity, dialogs.Count).ShouldBe((true, true, true, 2));
        return true;

        void Answer(CustomMessageBox dialog)
        {
            if (dialogs.Count == 2)
            {
                dialog.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, null);
                return;
            }

            SetActivity(true);
            closedByActivity = !dialog.IsVisible;
            SetActivity(false);
        }

        void SetActivity(bool active)
        {
            if (activity == "download") global.IsDownloading = active;
            else if (activity == "hide") window.IsVisible = !active;
            else if (active) global.BeginPlaySession();
            else global.EndPlaySession();
        }
    }, TestContext.Current.CancellationToken);
}
