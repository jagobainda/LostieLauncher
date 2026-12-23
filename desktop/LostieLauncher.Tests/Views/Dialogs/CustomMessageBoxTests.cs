using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LostieLauncher.Views.Dialogs;

namespace LostieLauncher.Tests.Views.Dialogs;

[Collection(AvaloniaCollection.Name)]
public class CustomMessageBoxTests(AvaloniaApplicationFixture fixture)
{
    [Theory]
    [InlineData(CustomMessageBoxButton.YesNo, Key.Enter, true)]
    [InlineData(CustomMessageBoxButton.YesNo, Key.Escape, false)]
    [InlineData(CustomMessageBoxButton.YesNo, Key.Y, true)]
    [InlineData(CustomMessageBoxButton.YesNo, Key.N, false)]
    [InlineData(CustomMessageBoxButton.OK, Key.Enter, true)]
    [InlineData(CustomMessageBoxButton.OK, Key.Escape, false)]
    public Task Show_WhenAnsweredWithTheKeyboard_ReturnsTheAnswer(CustomMessageBoxButton button, Key key, bool expected) => fixture.Dispatch(() =>
    {
        var result = ShowAndAnswer(button, CustomMessageBoxIcon.Update, dialog => Press(dialog, key));

        result.ShouldBe(expected);
    });

    [Theory]
    [InlineData(CustomMessageBoxButton.YesNo, "Sí", true)]
    [InlineData(CustomMessageBoxButton.YesNo, "No", false)]
    [InlineData(CustomMessageBoxButton.OK, "Aceptar", true)]
    public Task Show_WhenEnterIsPressedOnAFocusedButton_ReturnsThatButtonsAnswer(CustomMessageBoxButton button, string content, bool expected) => fixture.Dispatch(() =>
    {
        var result = ShowAndAnswer(button, CustomMessageBoxIcon.Update, dialog =>
        {
            VisibleButtons(dialog).Single(candidate => Equals(candidate.Content, content)).Focus();
            Press(dialog, Key.Enter);
        });

        result.ShouldBe(expected);
    });

    [Fact]
    public Task Show_WhenClosedWithoutAnswering_ReturnsFalse() => fixture.Dispatch(() =>
    {
        var result = ShowAndAnswer(CustomMessageBoxButton.YesNo, CustomMessageBoxIcon.Update, dialog => dialog.Close());

        result.ShouldBe(false);
    });

    [Theory]
    [InlineData(CustomMessageBoxButton.OK, CustomMessageBoxIcon.Update, "Update", new[] { "Aceptar" })]
    [InlineData(CustomMessageBoxButton.OK, CustomMessageBoxIcon.Information, "Information", new[] { "Aceptar" })]
    [InlineData(CustomMessageBoxButton.YesNo, CustomMessageBoxIcon.Error, "Alert", new[] { "Sí", "No" })]
    public Task Show_DisplaysTheTextsTheIconAndTheButtons(CustomMessageBoxButton button, CustomMessageBoxIcon icon, string expectedIcon, string[] expectedButtons) => fixture.Dispatch(() =>
    {
        string?[] texts = [];
        string? iconKind = null;
        object?[] buttons = [];

        ShowAndAnswer(button, icon, dialog =>
        {
            texts = [dialog.TitleText.Text, dialog.DescriptionText.Text];
            iconKind = dialog.TitleIcon.Kind;
            buttons = [.. VisibleButtons(dialog).Select(candidate => candidate.Content).Where(content => content is string)];
            dialog.Close();
        });

        texts.ShouldBe(["Title", "Description"]);
        iconKind.ShouldBe(expectedIcon);
        buttons.ShouldBe(expectedButtons);
    });

    [Fact]
    public Task Show_ExposesTheMessageAsAFocusableElementOutsideTheTabOrder() => fixture.Dispatch(() =>
    {
        var message = (Name: (string?)null, AcceptsFocus: false, IsTabStop: true);

        ShowAndAnswer(CustomMessageBoxButton.OK, CustomMessageBoxIcon.Update, dialog =>
        {
            var scrollViewer = dialog.GetVisualDescendants().OfType<ScrollViewer>().Single();
            message = (AutomationProperties.GetName(scrollViewer), scrollViewer.Focus(), scrollViewer.IsTabStop);
            dialog.Close();
        });

        message.ShouldBe(("Description", true, false));
    });

    [Fact]
    public Task Show_WhenCancelledWhileOpen_ClosesAndReturnsFalse() => fixture.Dispatch(() =>
    {
        using var cancellation = new CancellationTokenSource();

        var result = ShowAndAnswer(CustomMessageBoxButton.YesNo, CustomMessageBoxIcon.Error, _ => cancellation.Cancel(), cancellationToken: cancellation.Token);

        result.ShouldBe(false);
    });

    [Fact]
    public Task Show_WhenAlreadyCancelled_ReturnsFalseWithoutOpeningTheDialog() => fixture.Dispatch(() =>
    {
        var opened = false;
        using var subscription = Window.WindowOpenedEvent.AddClassHandler<CustomMessageBox>((_, _) => opened = true);

        var result = ShowAndAnswer(CustomMessageBoxButton.YesNo, CustomMessageBoxIcon.Error, _ => { }, cancellationToken: new CancellationToken(canceled: true));

        result.ShouldBe(false);
        opened.ShouldBeFalse();
    });

    [Fact]
    public Task Show_WhenNotDismissible_HasNoCloseButtonAndOnlyClosesWhenAccepted() => fixture.Dispatch(() =>
    {
        object?[] buttons = [];
        var afterEscape = false;
        var afterClose = false;

        var result = ShowAndAnswer(CustomMessageBoxButton.OK, CustomMessageBoxIcon.Update, dialog =>
        {
            buttons = [.. VisibleButtons(dialog).Select(button => button.Content)];
            Press(dialog, Key.Escape);
            afterEscape = dialog.IsVisible;
            dialog.Close();
            afterClose = dialog.IsVisible;
            Press(dialog, Key.Enter);
        }, isDismissible: false);

        buttons.ShouldBe(["Aceptar"]);
        (afterEscape, afterClose).ShouldBe((true, true));
        result.ShouldBe(true);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task Show_WhenNotDismissibleAndCancelled_ClosesAndReturnsFalse(bool fromAnotherThread) => fixture.Dispatch(() =>
    {
        using var cancellation = new CancellationTokenSource();
        CustomMessageBox? shown = null;

        var result = ShowAndAnswer(CustomMessageBoxButton.OK, CustomMessageBoxIcon.Update, dialog =>
        {
            shown = dialog;
            if (fromAnotherThread) ThreadPool.QueueUserWorkItem(_ => cancellation.Cancel());
            else cancellation.Cancel();
        }, isDismissible: false, cancellation.Token);

        result.ShouldBe(false);
        shown.ShouldNotBeNull().IsVisible.ShouldBeFalse();
    });

    [Fact]
    public Task Show_WhenNotDismissibleAndTheDialogBelowCloses_IsShownAgain() => fixture.Dispatch(() =>
    {
        _ = TestData.SettingsViewModel();
        var below = new Window();
        var main = new Window();
        main.Show();
        var shown = new List<CustomMessageBox>();
        using var subscription = Window.WindowOpenedEvent.AddClassHandler<CustomMessageBox>((dialog, _) =>
        {
            shown.Add(dialog);
            Dispatcher.UIThread.Post(() =>
            {
                if (shown.Count == 1) below.Close();
                else Press(dialog, Key.Enter);
            });
        });
        bool? result = null;
        Dispatcher.UIThread.Post(() => result = CustomMessageBox.Show("Title", "Description", owner: main, isDismissible: false));

        below.ShowAndWait(main);

        result.ShouldBe(true);
        shown.Count.ShouldBe(2);
        shown.ShouldAllBe(dialog => !dialog.IsVisible);
        main.Close();
    });

    private static bool? ShowAndAnswer(CustomMessageBoxButton button, CustomMessageBoxIcon icon, Action<CustomMessageBox> answer, bool isDismissible = true, CancellationToken cancellationToken = default)
    {
        _ = TestData.SettingsViewModel();
        var owner = new Window();
        owner.Show();
        Dispatcher.UIThread.Post(() =>
        {
            if (owner.OwnedWindows is [CustomMessageBox dialog]) answer(dialog);
        });

        var result = CustomMessageBox.Show("Title", "Description", button, icon, owner, isDismissible, cancellationToken);

        owner.Close();
        return result;
    }

    private static IEnumerable<Button> VisibleButtons(CustomMessageBox dialog) =>
        dialog.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible);

    private static void Press(Window window, Key key) => window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
}
