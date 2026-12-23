using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using LostieLauncher.Controls;

namespace LostieLauncher.Tests.Controls;

[Collection(AvaloniaCollection.Name)]
public class LauncherTextBoxTests(AvaloniaApplicationFixture fixture)
{
    [Theory]
    [InlineData("test alpha", 0, 0, Key.Right, 5)]
    [InlineData("test alpha", 2, 2, Key.Right, 5)]
    [InlineData("test alpha", 5, 5, Key.Right, 10)]
    [InlineData("test alpha", 10, 10, Key.Right, 10)]
    [InlineData("test alpha", 10, 10, Key.Left, 5)]
    [InlineData("test alpha", 5, 5, Key.Left, 0)]
    [InlineData("test alpha", 0, 0, Key.Left, 0)]
    [InlineData("test alpha", 7, 2, Key.Right, 10)]
    [InlineData("test alpha", 2, 7, Key.Left, 0)]
    [InlineData("test alpha", 2, 5, Key.Right, 5)]
    [InlineData("test alpha", 5, 7, Key.Left, 5)]
    [InlineData("  two  ", 0, 0, Key.Right, 2)]
    [InlineData("  two  ", 2, 2, Key.Right, 7)]
    [InlineData("abcd-ef", 0, 0, Key.Right, 4)]
    [InlineData("abcd-ef", 4, 4, Key.Right, 5)]
    [InlineData("don't go", 0, 0, Key.Right, 6)]
    [InlineData("don't go", 6, 6, Key.Left, 0)]
    public Task ControlArrow_WithVisibleText_MovesToTheStartOfAWord(string text, int anchor, int caret, Key key, int expected) => WithTextBox(text, anchor, caret, (window, textBox) =>
    {
        Press(window, key, RawInputModifiers.Control);

        (textBox.SelectionStart, textBox.SelectionEnd, textBox.CaretIndex).ShouldBe((expected, expected, expected));
    });

    [Theory]
    [InlineData(Key.Up, RawInputModifiers.Control, 0, 0)]
    [InlineData(Key.Down, RawInputModifiers.Control, 10, 10)]
    [InlineData(Key.Up, RawInputModifiers.Control | RawInputModifiers.Shift, 5, 0)]
    [InlineData(Key.Down, RawInputModifiers.Control | RawInputModifiers.Shift, 5, 10)]
    [InlineData(Key.PageDown, RawInputModifiers.Control, 5, 5)]
    [InlineData(Key.PageUp, RawInputModifiers.Control, 5, 5)]
    public Task ControlVerticalKey_MovesToAnEndAndNeverLeavesTheField(Key key, RawInputModifiers modifiers, int expectedStart, int expectedEnd) => WithTextBox("test alpha", 5, 5, (window, textBox) =>
    {
        var reachedTheWindow = false;
        window.KeyDown += (_, _) => reachedTheWindow = true;

        Press(window, key, modifiers);

        (textBox.SelectionStart, textBox.SelectionEnd, reachedTheWindow).ShouldBe((expectedStart, expectedEnd, false));
    });

    [Theory]
    [InlineData(true, "")]
    [InlineData(false, "test")]
    public Task Text_WhenItChangesInAReadOnlyField_ClearsTheSelection(bool isReadOnly, string expected) => WithTextBox("test alpha", 0, 4, (_, textBox) =>
    {
        textBox.IsReadOnly = isReadOnly;

        textBox.Text = "test beta";

        textBox.SelectedText.ShouldBe(expected);
    });

    [Theory]
    [InlineData(0, 0, Key.Right, "test ")]
    [InlineData(0, 5, Key.Right, "test alpha")]
    [InlineData(10, 10, Key.Left, "alpha")]
    [InlineData(5, 7, Key.Left, "")]
    public Task ControlShiftArrow_WithVisibleText_SelectsUpToTheStartOfAWord(int anchor, int caret, Key key, string expected) => WithTextBox("test alpha", anchor, caret, (window, textBox) =>
    {
        Press(window, key, RawInputModifiers.Control | RawInputModifiers.Shift);

        (textBox.SelectionStart, textBox.SelectedText).ShouldBe((anchor, expected));
    });

    [Theory]
    [InlineData(0, 0, Key.Delete, "alpha")]
    [InlineData(4, 4, Key.Delete, "testalpha")]
    [InlineData(5, 5, Key.Delete, "test ")]
    [InlineData(1, 3, Key.Delete, "tt alpha")]
    [InlineData(5, 5, Key.Back, "alpha")]
    [InlineData(10, 10, Key.Back, "test ")]
    [InlineData(1, 3, Key.Back, "tt alpha")]
    public Task ControlDeletion_WithVisibleText_RemovesUpToTheStartOfAWord(int anchor, int caret, Key key, string expected) => WithTextBox("test alpha", anchor, caret, (window, textBox) =>
    {
        Press(window, key, RawInputModifiers.Control);

        textBox.Text.ShouldBe(expected);
    });

    [Fact]
    public Task ControlDeletion_OnReadOnlyText_DoesNothing() => WithTextBox("test alpha", 0, 0, (window, textBox) =>
    {
        textBox.IsReadOnly = true;

        Press(window, Key.Delete, RawInputModifiers.Control);

        (textBox.Text, textBox.SelectedText).ShouldBe(("test alpha", ""));
    });

    [Theory]
    [InlineData(0, 0, Key.Right, 10)]
    [InlineData(3, 3, Key.Right, 10)]
    [InlineData(10, 10, Key.Right, 10)]
    [InlineData(0, 0, Key.Left, 0)]
    [InlineData(7, 7, Key.Left, 0)]
    [InlineData(10, 10, Key.Left, 0)]
    [InlineData(2, 6, Key.Right, 10)]
    [InlineData(6, 2, Key.Right, 10)]
    [InlineData(2, 6, Key.Left, 0)]
    [InlineData(6, 2, Key.Left, 0)]
    public Task ControlArrow_WithHiddenText_MovesToTheEdge(int anchor, int caret, Key key, int expected) => WithTextBox("test alpha", anchor, caret, (window, textBox) =>
    {
        textBox.PasswordChar = '●';

        Press(window, key, RawInputModifiers.Control);

        (textBox.SelectionStart, textBox.SelectionEnd, textBox.CaretIndex, textBox.Text).ShouldBe((expected, expected, expected, "test alpha"));
    });

    [Theory]
    [InlineData(0, 0, Key.Right, 10)]
    [InlineData(3, 3, Key.Right, 10)]
    [InlineData(10, 10, Key.Right, 10)]
    [InlineData(0, 0, Key.Left, 0)]
    [InlineData(7, 7, Key.Left, 0)]
    [InlineData(10, 10, Key.Left, 0)]
    [InlineData(2, 6, Key.Left, 0)]
    [InlineData(6, 2, Key.Right, 10)]
    public Task ControlShiftArrow_WithHiddenText_SelectsUpToTheEdge(int anchor, int caret, Key key, int expected) => WithTextBox("test alpha", anchor, caret, (window, textBox) =>
    {
        textBox.PasswordChar = '●';

        Press(window, key, RawInputModifiers.Control | RawInputModifiers.Shift);

        (textBox.SelectionStart, textBox.SelectionEnd).ShouldBe((anchor, expected));
    });

    [Theory]
    [InlineData(0, 0, Key.Delete, "", 0)]
    [InlineData(3, 3, Key.Delete, "tes", 3)]
    [InlineData(10, 10, Key.Delete, "test alpha", 10)]
    [InlineData(0, 0, Key.Back, "test alpha", 0)]
    [InlineData(7, 7, Key.Back, "pha", 0)]
    [InlineData(10, 10, Key.Back, "", 0)]
    [InlineData(2, 6, Key.Delete, "telpha", 2)]
    [InlineData(6, 2, Key.Back, "telpha", 2)]
    public Task ControlDeletion_WithHiddenText_RemovesUpToTheEdge(int anchor, int caret, Key key, string expected, int expectedCaret) => WithTextBox("test alpha", anchor, caret, (window, textBox) =>
    {
        textBox.PasswordChar = '●';

        Press(window, key, RawInputModifiers.Control);

        (textBox.Text, textBox.CaretIndex, textBox.SelectedText, textBox.PasswordChar).ShouldBe((expected, expectedCaret, "", '●'));
    });

    [Theory]
    [InlineData('\0')]
    [InlineData('●')]
    public Task ControlDeletion_IsUndoneInOneStep(char passwordChar) => WithTextBox("test alpha", 5, 5, (window, textBox) =>
    {
        textBox.PasswordChar = passwordChar;

        Press(window, Key.Delete, RawInputModifiers.Control);
        Press(window, Key.Z, RawInputModifiers.Control);

        textBox.Text.ShouldBe("test alpha");
    });

    private static void Press(Window window, Key key, RawInputModifiers modifiers) => window.KeyPress(key, modifiers, PhysicalKey.None, null);

    private Task WithTextBox(string text, int anchor, int caret, Action<Window, LauncherTextBox> act) => fixture.Dispatch(() =>
    {
        var textBox = new LauncherTextBox { Text = text };
        var window = new Window { Content = textBox };
        window.Show();
        textBox.Focus();
        (textBox.SelectionStart, textBox.SelectionEnd) = (anchor, caret);

        act(window, textBox);

        window.Close();
    });
}
