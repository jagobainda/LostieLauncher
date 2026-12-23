using Avalonia.Controls;
using Avalonia.Threading;
using LostieLauncher.Views.Dialogs;

namespace LostieLauncher.Tests.Views.Dialogs;

[Collection(AvaloniaCollection.Name)]
public class SynchronousDialogTests(AvaloniaApplicationFixture fixture)
{
    [Fact]
    public Task ShowAndWait_WithAVisibleOwner_IsModalUntilTheDialogCloses() => fixture.Dispatch(() =>
    {
        var owner = ShowOwner();
        var dialog = new Window();
        var whileOpen = (IsVisible: false, IsDialog: false, Owner: (WindowBase?)null, Topmost: true);
        Dispatcher.UIThread.Post(() =>
        {
            whileOpen = (dialog.IsVisible, dialog.IsDialog, dialog.Owner, dialog.Topmost);
            dialog.Close();
        });

        dialog.ShowAndWait(owner);

        whileOpen.ShouldBe((true, true, owner, false));
        dialog.IsVisible.ShouldBeFalse();
        owner.Close();
    });

    [Fact]
    public Task ShowAndWait_WithoutAVisibleOwner_ShowsATopmostWindowUntilItCloses() => fixture.Dispatch(() =>
    {
        var dialog = new Window();
        var whileOpen = (IsVisible: false, Owner: (WindowBase?)dialog, Topmost: false);
        Dispatcher.UIThread.Post(() =>
        {
            whileOpen = (dialog.IsVisible, dialog.Owner, dialog.Topmost);
            dialog.Close();
        });

        dialog.ShowAndWait(new Window());

        whileOpen.ShouldBe((true, null, true));
        dialog.IsVisible.ShouldBeFalse();
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task ShowAndWait_WhenTheDialogCloses_ReturnsTheFocusToTheOwner(bool focusInsideDialog) => fixture.Dispatch(() =>
    {
        var button = new Button();
        var insideButton = new Button();
        var owner = new Window { Content = button };
        var dialog = new Window { Content = insideButton };
        owner.Show();
        Dispatcher.UIThread.RunJobs();
        button.Focus();
        dialog.Opened += (_, _) => owner.FocusManager!.Focus(null);
        Dispatcher.UIThread.Post(() =>
        {
            if (focusInsideDialog) insideButton.Focus();
            dialog.Close();
        });

        dialog.ShowAndWait(owner);

        owner.FocusManager!.GetFocusedElement().ShouldBe(button);
        owner.Close();
    });

    [Fact]
    public Task ShowAndWait_WhenTheOwnerIsHidden_ReturnsAndClosesTheDialog() => fixture.Dispatch(() =>
    {
        var owner = ShowOwner();
        var dialog = new Window();
        var closed = false;
        dialog.Closed += (_, _) => closed = true;
        Dispatcher.UIThread.Post(owner.Hide);

        dialog.ShowAndWait(owner);

        closed.ShouldBeTrue();
        owner.Close();
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task ShowAndWait_WhenCancelledFromAnotherThread_ClosesTheDialog(bool ownerIsVisible) => fixture.Dispatch(() =>
    {
        using var cancellation = new CancellationTokenSource();
        var owner = ownerIsVisible ? ShowOwner() : new Window();
        var dialog = new Window();
        var wasVisible = false;
        Dispatcher.UIThread.Post(() =>
        {
            wasVisible = dialog.IsVisible;
            ThreadPool.QueueUserWorkItem(_ => cancellation.Cancel());
        });

        dialog.ShowAndWait(owner, cancellation.Token);

        wasVisible.ShouldBeTrue();
        dialog.IsVisible.ShouldBeFalse();
        owner.Close();
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task ShowAndWait_WhenDownloadEnds_DismissesConfirmationBeforeAnyError(bool downloadFailed) => fixture.Dispatch(() =>
    {
        using var dismissal = new CancellationTokenSource();
        var owner = ShowOwner();
        var confirmation = new Window();
        var closed = false;
        var dismissed = false;
        var errorOwner = (WindowBase?)null;
        confirmation.Closed += (_, _) => closed = true;
        Dispatcher.UIThread.Post(() =>
        {
            dismissal.Cancel();
            dismissed = closed && !confirmation.IsVisible;
            if (!downloadFailed) return;

            var error = new Window();
            Dispatcher.UIThread.Post(() =>
            {
                errorOwner = error.Owner;
                error.Close();
            });
            error.ShowAndWait(owner);
        });

        confirmation.ShowAndWait(owner, dismissal.Token);

        owner.Close();
        dismissed.ShouldBeTrue();
        if (downloadFailed) errorOwner.ShouldBe(owner);
    });

    [Fact]
    public Task ShowAndWait_WithAnotherDialogOpen_IsOwnedByItAndOutlivesItsCancellation() => fixture.Dispatch(() =>
    {
        using var cancellation = new CancellationTokenSource();
        var owner = ShowOwner();
        var first = new Window();
        var second = new Window();
        var secondOwner = (WindowBase?)null;
        var secondVisibleAfterCancellation = false;
        Dispatcher.UIThread.Post(() =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                secondOwner = second.Owner;
                cancellation.Cancel();
                Dispatcher.UIThread.Post(() =>
                {
                    secondVisibleAfterCancellation = second.IsVisible;
                    second.Close();
                });
            });
            second.ShowAndWait(owner);
        });

        first.ShowAndWait(owner, cancellation.Token);

        secondOwner.ShouldBe(first);
        secondVisibleAfterCancellation.ShouldBeTrue();
        first.IsVisible.ShouldBeFalse();
        owner.Close();
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task ShowAndWait_WhenCalledWhileAnotherDialogIsOpening_IsOwnedByIt(bool ownerIsVisible) => fixture.Dispatch(() =>
    {
        var owner = ownerIsVisible ? ShowOwner() : new Window();
        var first = new Window();
        var second = new Window();
        var secondOwner = (WindowBase?)null;
        first.Opened += (_, _) =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                secondOwner = second.Owner;
                second.Close();
            });
            second.ShowAndWait(owner);
            first.Close();
        };

        first.ShowAndWait(owner);

        secondOwner.ShouldBe(first);
        first.IsVisible.ShouldBeFalse();
        owner.Close();
    });

    [Fact]
    public Task ShowAndWait_WhenShowingTheDialogThrows_ClosesItAndKeepsTheOneBelowAsTheNextOwner() => fixture.Dispatch(() =>
    {
        var owner = ShowOwner();
        var first = new Window();
        var failing = new Window();
        var next = new Window();
        var exception = (Exception?)null;
        var nextOwner = (WindowBase?)null;
        failing.Opened += (_, _) => throw new InvalidOperationException();
        Dispatcher.UIThread.Post(() =>
        {
            exception = Record.Exception(() => failing.ShowAndWait(owner));
            Dispatcher.UIThread.Post(() =>
            {
                nextOwner = next.Owner;
                next.Close();
            });
            next.ShowAndWait(owner);
            first.Close();
        });

        first.ShowAndWait(owner);

        exception.ShouldBeOfType<InvalidOperationException>();
        failing.IsVisible.ShouldBeFalse();
        nextOwner.ShouldBe(first);
        owner.Close();
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task ShowAndWait_WhenTheDialogIsLargerThanTheWorkArea_LimitsItsSize(bool ownerIsVisible) => fixture.Dispatch(() =>
    {
        var owner = ownerIsVisible ? ShowOwner() : new Window();
        var screen = owner.Screens.Primary.ShouldNotBeNull();
        var dialog = new Window { Width = 10000, Height = 10000, MinWidth = 10000, MinHeight = 10000 };
        Dispatcher.UIThread.Post(dialog.Close);

        dialog.ShowAndWait(owner);

        dialog.MaxWidth.ShouldBe(screen.WorkingArea.Width / screen.Scaling);
        dialog.MaxHeight.ShouldBe(screen.WorkingArea.Height / screen.Scaling);
        dialog.MinWidth.ShouldBe(dialog.MaxWidth);
        dialog.MinHeight.ShouldBe(dialog.MaxHeight);
        owner.Close();
    });

    private static Window ShowOwner()
    {
        var owner = new Window();
        owner.Show();
        return owner;
    }
}
