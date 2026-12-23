using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LostieLauncher.Content;
using LostieLauncher.Models;
using LostieLauncher.Views.Dialogs;

namespace LostieLauncher.Tests.Views.Dialogs;

[Collection(AvaloniaCollection.Name)]
public class DialogKeyboardTests(AvaloniaApplicationFixture fixture)
{
    private static readonly IStrings Strings = new Esp();

    [Theory]
    [InlineData("Message", "Cerrar", Key.Right, "Cerrar")]
    [InlineData("Message", "Cerrar", Key.Down, "Aceptar")]
    [InlineData("Message", "Aceptar", Key.Down, "Cerrar")]
    [InlineData("Question", "Cerrar", Key.Left, "Sí")]
    [InlineData("Question", "Cerrar", Key.Right, "Cerrar")]
    [InlineData("Question", "Cerrar", Key.Down, "No")]
    [InlineData("Question", "Sí", Key.Down, "Sí")]
    [InlineData("Question", "Sí", Key.Left, "No")]
    [InlineData("Question", "No", Key.Right, "Sí")]
    [InlineData("SpecialVersion", "Cerrar", Key.Left, "ConfirmButton")]
    [InlineData("SpecialVersion", "Cerrar", Key.Right, "KeyBox")]
    [InlineData("SpecialVersion", "Cerrar", Key.Up, "CancelButton")]
    [InlineData("SpecialVersion", "Cerrar", Key.Down, "ToggleVisibilityButton")]
    [InlineData("SpecialVersion", "ConfirmButton", Key.Down, "KeyBox")]
    [InlineData("SpecialVersion", "CancelButton", Key.Right, "ToggleVisibilityButton")]
    [InlineData("SpecialVersion", "CancelButton", Key.Down, "Cerrar")]
    [InlineData("SpecialVersion", "ToggleVisibilityButton", Key.Down, "ToggleVisibilityButton")]
    [InlineData("SpecialVersion", "ToggleVisibilityButton", Key.Left, "ToggleVisibilityButton")]
    [InlineData("Download", "Cerrar", Key.Left, "DownloadButton")]
    [InlineData("Download", "Cerrar", Key.Right, "ViewPageButton")]
    [InlineData("Download", "Cerrar", Key.Down, "DownloadPathText")]
    [InlineData("Download", "DownloadButton", Key.Up, "KeyBox")]
    [InlineData("Download", "DownloadButton", Key.Down, "ViewPageButton")]
    [InlineData("Download", "CancelButton", Key.Up, "ToggleVisibilityButton")]
    [InlineData("Welcome", "Cerrar", Key.Left, "Cerrar")]
    [InlineData("Welcome", "Cerrar", Key.Right, "RepositoryButton")]
    [InlineData("Welcome", "Cerrar", Key.Down, "ComboBox")]
    [InlineData("Welcome", "ContinueButton", Key.Left, "ContinueButton")]
    [InlineData("Welcome", "ContinueButton", Key.Down, "Cerrar")]
    public Task Arrow_FromEachControl_MovesTheFocusToTheExpectedControl(string kind, string from, Key key, string to) => WithDialog(kind, dialog =>
    {
        (Reach(), Reach(RawInputModifiers.Control), Reach(RawInputModifiers.Shift), Reach(RawInputModifiers.Alt)).ShouldBe((to, to, to, from));

        string? Reach(RawInputModifiers modifiers = RawInputModifiers.None)
        {
            Find(dialog, from).Focus();
            Press(dialog, key, modifiers);
            return Focused(dialog);
        }
    });

    [Theory]
    [InlineData("SpecialVersion", 1.25, "ConfirmButton")]
    [InlineData("SpecialVersion", 1.5, "ConfirmButton")]
    [InlineData("SpecialVersion", 1.75, "ConfirmButton")]
    [InlineData("Download", 1.25, "DownloadButton")]
    [InlineData("Download", 1.5, "DownloadButton")]
    [InlineData("Download", 1.75, "DownloadButton")]
    public Task Arrow_WithAFractionalScale_ReachesTheSameControl(string kind, double scale, string to) => WithDialog(kind, dialog =>
    {
        dialog.SetRenderScaling(scale);
        Dispatcher.UIThread.RunJobs();
        Find(dialog, "Cerrar").Focus();

        Press(dialog, Key.Left);

        Focused(dialog).ShouldBe(to);
    });

    [Theory]
    [InlineData("Message")]
    [InlineData("SpecialVersion")]
    [InlineData("Download")]
    [InlineData("Welcome")]
    public Task Arrow_RightAfterOpening_DoesNotMoveTheFocus(string kind) => WithDialog(kind, dialog =>
    {
        Press(dialog, Key.Down);

        Focused(dialog).ShouldBeNull();
    });

    [Theory]
    [InlineData(0, Key.Left, 0)]
    [InlineData(0, Key.Up, 0)]
    [InlineData(0, Key.Right, 1)]
    [InlineData(3, Key.Left, 2)]
    [InlineData(3, Key.Right, 4)]
    [InlineData(6, Key.Right, 6)]
    [InlineData(6, Key.Down, 6)]
    public Task Arrow_InsideTheKeyField_OnlyMovesTheCaret(int caret, Key key, int expected) => WithDialog("SpecialVersion", dialog =>
    {
        var keyBox = (TextBox)Find(dialog, "KeyBox");
        keyBox.Text = "abcdef";
        keyBox.Focus();
        keyBox.CaretIndex = caret;

        Press(dialog, key);

        (Focused(dialog), keyBox.CaretIndex).ShouldBe(("KeyBox", expected));
    });

    [Fact]
    public Task ShiftArrow_InsideTheKeyField_SelectsText() => WithDialog("SpecialVersion", dialog =>
    {
        var keyBox = (TextBox)Find(dialog, "KeyBox");
        keyBox.Text = "abcdef";
        keyBox.Focus();
        keyBox.CaretIndex = 6;

        Press(dialog, Key.Left, RawInputModifiers.Shift);
        Press(dialog, Key.Left, RawInputModifiers.Shift);

        (Focused(dialog), keyBox.SelectedText).ShouldBe(("KeyBox", "ef"));
    });

    [Theory]
    [InlineData(Key.Down, 0, 1)]
    [InlineData(Key.Right, 0, 1)]
    [InlineData(Key.Up, 1, 0)]
    [InlineData(Key.Left, 1, 0)]
    [InlineData(Key.Up, 0, 0)]
    [InlineData(Key.Down, 7, 7)]
    public Task Arrow_OnTheClosedLanguageList_OnlyChangesTheLanguage(Key key, int selected, int expected) => WithDialog("Welcome", dialog =>
    {
        var languages = (ComboBox)Find(dialog, "ComboBox");
        languages.SelectedIndex = selected;
        languages.Focus();

        Press(dialog, key);

        (Focused(dialog), languages.SelectedIndex, languages.IsDropDownOpen).ShouldBe(("ComboBox", expected, false));
    });

    [Theory]
    [InlineData(Key.Down, RawInputModifiers.None, 1)]
    [InlineData(Key.Up, RawInputModifiers.None, 0)]
    [InlineData(Key.Right, RawInputModifiers.None, 0)]
    [InlineData(Key.Left, RawInputModifiers.Alt, 0)]
    public Task Arrow_OnTheOpenLanguageList_StaysInTheList(Key key, RawInputModifiers modifiers, int expected) => WithDialog("Welcome", dialog =>
    {
        var languages = (ComboBox)Find(dialog, "ComboBox");
        languages.SelectedIndex = 0;
        languages.Focus();
        Press(dialog, Key.Down, RawInputModifiers.Alt);
        Dispatcher.UIThread.RunJobs();

        Press(dialog, key, modifiers);

        var focusedItem = Enumerable.Range(0, languages.ItemCount).Single(index => languages.ContainerFromIndex(index) is { IsFocused: true });
        (focusedItem, languages.SelectedIndex, languages.IsDropDownOpen).ShouldBe((expected, 0, true));
    });

    [Fact]
    public Task Arrow_InsideALongMessage_OnlyScrollsIt() => WithDialog("LongQuestion", dialog =>
    {
        var message = dialog.GetVisualDescendants().OfType<ScrollViewer>().Single();
        message.Focus();
        var bottom = message.ScrollBarMaximum.Y;

        Press(dialog, Key.Down);
        var afterDown = message.Offset.Y;
        Press(dialog, Key.Up);
        var afterUp = message.Offset.Y;
        Press(dialog, Key.Right);
        message.ScrollToEnd();
        Press(dialog, Key.Down);

        (afterDown, afterUp, message.Offset.Y).ShouldBe((16, 0, bottom));
        bottom.ShouldBeGreaterThan(16);
        message.IsFocused.ShouldBeTrue();
    });

    [Fact]
    public Task Press_OnTheScrollBarOfALongMessage_KeepsTheFocus() => WithDialog("LongQuestion", dialog =>
    {
        var message = dialog.GetVisualDescendants().OfType<ScrollViewer>().Single();
        var bar = message.GetVisualDescendants().OfType<ScrollBar>().Single();
        var point = bar.TranslatePoint(new Point(4, bar.Bounds.Height - 10), dialog)!.Value;
        Find(dialog, "No").Focus();

        dialog.MouseMove(point);
        dialog.MouseDown(point, MouseButton.Left);
        dialog.MouseUp(point, MouseButton.Left);

        message.Offset.Y.ShouldBeGreaterThan(0);
        Focused(dialog).ShouldBe("No");
    });

    [Theory]
    [InlineData("LongDownload", "ToggleVisibilityButton", Key.Down, 36)]
    [InlineData("LongDownload", "ToggleVisibilityButton", Key.Up, 4)]
    [InlineData("LongDownload", "ToggleVisibilityButton", Key.Right, 20)]
    [InlineData("LongDownload", "KeyBox", Key.Down, 20)]
    [InlineData("Welcome", "ComboBox", Key.Up, 20)]
    public Task Arrow_InsideScrollableContent_OnlyScrollsItFromAButton(string kind, string from, Key key, double expected) => WithDialog(kind, dialog =>
    {
        dialog.Height = 300;
        Dispatcher.UIThread.RunJobs();
        var content = dialog.GetVisualDescendants().OfType<ScrollViewer>().First();
        Find(dialog, from).Focus();
        content.Offset = new Vector(0, 20);

        Press(dialog, key);

        (Focused(dialog), content.Offset.Y).ShouldBe((from, expected));
    });

    [Fact]
    public Task Arrow_IntoHiddenContent_ScrollsToTheFocusedControl() => WithDialog("LongDownload", dialog =>
    {
        var content = dialog.GetVisualDescendants().OfType<ScrollViewer>().First();
        Find(dialog, "DownloadButton").Focus();

        Press(dialog, Key.Up);
        Dispatcher.UIThread.RunJobs();

        Focused(dialog).ShouldBe("KeyBox");
        content.Offset.Y.ShouldBeGreaterThan(0);
    });

    [Theory]
    [InlineData("Message")]
    [InlineData("SpecialVersion")]
    [InlineData("Download")]
    [InlineData("Welcome")]
    public Task ToolTip_OfTheCloseButton_OnlyOpensWhenReachedWithTheKeyboard(string kind) => WithDialog(kind, dialog =>
    {
        var close = Find(dialog, "Cerrar");
        ToolTip.SetShowDelay(close, 20);

        Wait(100);
        var rightAfterOpening = ToolTip.GetIsOpen(close);
        Press(dialog, Key.Tab);
        Wait(100);
        var afterTab = ToolTip.GetIsOpen(close);
        Press(dialog, Key.LeftCtrl);
        var afterControl = ToolTip.GetIsOpen(close);

        (rightAfterOpening, afterTab, afterControl, Focused(dialog)).ShouldBe((false, true, false, "Cerrar"));
    });

    [Fact]
    public Task ToolTip_WhenAnArrowReachesTheVisibilityButton_Opens() => WithDialog("SpecialVersion", dialog =>
    {
        var toggle = Find(dialog, "ToggleVisibilityButton");
        ToolTip.SetShowDelay(toggle, 20);
        Press(dialog, Key.Tab);

        Press(dialog, Key.Down);
        Wait(100);

        (Focused(dialog), ToolTip.GetIsOpen(toggle)).ShouldBe(("ToggleVisibilityButton", true));
    });

    [Theory]
    [InlineData(Key.Space)]
    [InlineData(Key.Enter)]
    public Task ToolTip_WhenTheButtonIsPressedWithTheKeyboard_StaysOpen(Key key) => WithDialog("SpecialVersion", dialog =>
    {
        var toggle = Find(dialog, "ToggleVisibilityButton");
        ToolTip.SetShowDelay(toggle, 20);
        Find(dialog, "KeyBox").Focus();
        Press(dialog, Key.Tab);
        Wait(100);

        Press(dialog, key);
        Wait(100);

        (Focused(dialog), ToolTip.GetIsOpen(toggle)).ShouldBe(("ToggleVisibilityButton", true));
    });

    private Task WithDialog(string kind, Action<Window> act) => fixture.Dispatch(() =>
    {
        _ = TestData.SettingsViewModel();
        var owner = new Window();
        owner.Show();
        var acted = false;
        Dispatcher.UIThread.Post(() =>
        {
            var dialog = owner.OwnedWindows.Single();
            try
            {
                act(dialog);
                acted = true;
            }
            finally
            {
                dialog.Close();
            }
        });

        Show(kind, owner);

        owner.Close();
        acted.ShouldBeTrue();
    });

    private static void Show(string kind, Window owner)
    {
        var description = kind.StartsWith("Long", StringComparison.Ordinal) ? string.Concat(Enumerable.Repeat("Description ", 400)) : "Description";
        var game = new GameInfo { Nombre = "Game", Descripcion = description, Url = "https://example.com" };

        if (kind == "Welcome") WelcomeDialog.Show(owner);
        else if (kind == "SpecialVersion") SpecialVersionDialog.Show(Strings, owner);
        else if (kind.EndsWith("Download", StringComparison.Ordinal)) DownloadConfirmDialog.Show(game, new GameDownloadArgs("id", "v1", "/game.zip"), @"C:\Games", Strings, owner);
        else CustomMessageBox.Show("Title", description, kind == "Message" ? CustomMessageBoxButton.OK : CustomMessageBoxButton.YesNo, owner: owner);
    }

    private static Control Find(Window dialog, string name) =>
        dialog.GetVisualDescendants().OfType<Control>().Single(control => control.Focusable && control.IsEffectivelyVisible && Identify(control) == name);

    private static string? Focused(Window dialog) => dialog.FocusManager!.GetFocusedElement() is Control control ? Identify(control) : null;

    private static string? Identify(Control control) => control is ComboBox
        ? nameof(ComboBox)
        : (control.Name == nameof(CustomMessageBox.CloseButton) ? null : control.Name) ?? AutomationProperties.GetName(control) ?? (control as Button)?.Content as string;

    private static void Press(Window dialog, Key key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        dialog.KeyPress(key, modifiers, PhysicalKey.None, null);
        dialog.KeyRelease(key, modifiers, PhysicalKey.None, null);
    }

    private static void Wait(int milliseconds)
    {
        var frame = new DispatcherFrame();
        DispatcherTimer.RunOnce(() => frame.Continue = false, TimeSpan.FromMilliseconds(milliseconds));
        Dispatcher.UIThread.PushFrame(frame);
    }
}
