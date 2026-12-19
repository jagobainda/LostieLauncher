using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using LostieLauncher.Controls;

namespace LostieLauncher.Tests.Controls;

[Collection(AvaloniaCollection.Name)]
public class LauncherComboBoxTests(AvaloniaApplicationFixture fixture)
{
    [Theory]
    [InlineData(Key.Enter, RawInputModifiers.None, 1, false)]
    [InlineData(Key.Space, RawInputModifiers.None, 1, false)]
    [InlineData(Key.F4, RawInputModifiers.None, 1, true)]
    [InlineData(Key.Down, RawInputModifiers.Alt, 1, true)]
    [InlineData(Key.Up, RawInputModifiers.Alt, 1, true)]
    [InlineData(Key.Left, RawInputModifiers.Alt, 1, false)]
    [InlineData(Key.Down, RawInputModifiers.None, 2, false)]
    [InlineData(Key.Up, RawInputModifiers.None, 0, false)]
    [InlineData(Key.Right, RawInputModifiers.None, 2, false)]
    [InlineData(Key.Left, RawInputModifiers.None, 0, false)]
    [InlineData(Key.End, RawInputModifiers.None, 3, false)]
    [InlineData(Key.Home, RawInputModifiers.None, 0, false)]
    public Task ClosedList_WhenAKeyIsPressed_BehavesAsInWpf(Key key, RawInputModifiers modifiers, int expectedIndex, bool expectedOpen) => fixture.Dispatch(() =>
    {
        var (window, comboBox) = ShowComboBox(selectedIndex: 1);

        Press(window, key, modifiers);

        (comboBox.SelectedIndex, comboBox.IsDropDownOpen).ShouldBe((expectedIndex, expectedOpen));
        window.Close();
    });

    [Theory]
    [InlineData(Key.Left, 0)]
    [InlineData(Key.Right, 3)]
    public Task ClosedList_AtTheEnds_KeepsTheSelection(Key key, int selectedIndex) => fixture.Dispatch(() =>
    {
        var (window, comboBox) = ShowComboBox(selectedIndex);

        Press(window, key);

        comboBox.SelectedIndex.ShouldBe(selectedIndex);
        window.Close();
    });

    [Theory]
    [InlineData(Key.Enter, RawInputModifiers.None, 2, false)]
    [InlineData(Key.F4, RawInputModifiers.None, 2, false)]
    [InlineData(Key.Down, RawInputModifiers.Alt, 2, false)]
    [InlineData(Key.Up, RawInputModifiers.Alt, 2, false)]
    [InlineData(Key.Escape, RawInputModifiers.None, 1, false)]
    [InlineData(Key.Space, RawInputModifiers.None, 1, true)]
    [InlineData(Key.Left, RawInputModifiers.None, 1, true)]
    [InlineData(Key.Home, RawInputModifiers.None, 1, true)]
    public Task OpenList_WithAnotherItemFocused_BehavesAsInWpf(Key key, RawInputModifiers modifiers, int expectedIndex, bool expectedOpen) => fixture.Dispatch(() =>
    {
        var (window, comboBox) = ShowComboBox(selectedIndex: 1);
        Open(comboBox, focusedIndex: 2);

        Press(window, key, modifiers);

        (comboBox.SelectedIndex, comboBox.IsDropDownOpen).ShouldBe((expectedIndex, expectedOpen));
        window.Close();
    });

    [Theory]
    [InlineData(Key.Enter)]
    [InlineData(Key.F4)]
    public Task OpenList_WhenTheSelectedItemIsConfirmedWithControl_NeverDeselectsIt(Key key) => fixture.Dispatch(() =>
    {
        var (window, comboBox) = ShowComboBox(selectedIndex: 1);
        var selections = RecordSelections(comboBox);
        Open(comboBox, focusedIndex: 1);

        Press(window, key, RawInputModifiers.Control);

        selections.ShouldBeEmpty();
        (comboBox.SelectedIndex, comboBox.IsDropDownOpen).ShouldBe((1, false));
        window.Close();
    });

    [Theory]
    [InlineData(1, new int[0])]
    [InlineData(3, new[] { 3 })]
    public Task OpenList_WhenAnItemIsClickedWithControl_OnlyChangesTheSelectionToThatItem(int clickedIndex, int[] expectedSelections) => fixture.Dispatch(() =>
    {
        var (window, comboBox) = ShowComboBox(selectedIndex: 1);
        var selections = RecordSelections(comboBox);
        Open(comboBox, focusedIndex: 1);

        Click(comboBox.ContainerFromIndex(clickedIndex)!, MouseButton.Left, RawInputModifiers.Control);

        selections.ShouldBe(expectedSelections);
        (comboBox.SelectedIndex, comboBox.IsDropDownOpen).ShouldBe((clickedIndex, false));
        window.Close();
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task AltF4_OnlyReachesTheWindowWhenTheListIsClosed(bool open) => fixture.Dispatch(() =>
    {
        var (window, comboBox) = ShowComboBox(selectedIndex: 1);
        var reachedTheWindow = false;
        window.KeyDown += (_, _) => reachedTheWindow = true;
        if (open) Open(comboBox, focusedIndex: 2);

        Press(window, Key.F4, RawInputModifiers.Alt);

        reachedTheWindow.ShouldBe(!open);
        (comboBox.SelectedIndex, comboBox.IsDropDownOpen).ShouldBe((1, open));
        window.Close();
    });

    [Fact]
    public Task OpenList_WhenThePointerMovesOverAnItem_LeavesItReadyToConfirm() => fixture.Dispatch(() =>
    {
        var (window, comboBox) = ShowComboBox(selectedIndex: 1);
        Open(comboBox, focusedIndex: 1);
        var (popup, position) = Locate(comboBox.ContainerFromIndex(3)!);

        popup.MouseMove(position);
        var indexBeforeConfirming = comboBox.SelectedIndex;
        Press(window, Key.Enter);

        indexBeforeConfirming.ShouldBe(1);
        (comboBox.SelectedIndex, comboBox.IsDropDownOpen).ShouldBe((3, false));
        window.Close();
    });

    [Theory]
    [InlineData(MouseButton.Left, true, 3)]
    [InlineData(MouseButton.Right, false, 1)]
    public Task Mouse_OnlyOpensTheListAndChoosesWithTheLeftButton(MouseButton button, bool expectedOpen, int expectedIndex) => fixture.Dispatch(() =>
    {
        var (window, comboBox) = ShowComboBox(selectedIndex: 1);

        Click(comboBox, button);
        var opened = comboBox.IsDropDownOpen;
        Open(comboBox, focusedIndex: 1);
        Click(comboBox.ContainerFromIndex(3)!, button);

        opened.ShouldBe(expectedOpen);
        comboBox.SelectedIndex.ShouldBe(expectedIndex);
        window.Close();
    });

    [Fact]
    public Task OpenList_WhenTheButtonIsReleasedOutsideTheItem_DoesNotChooseIt() => fixture.Dispatch(() =>
    {
        var (window, comboBox) = ShowComboBox(selectedIndex: 1);
        Open(comboBox, focusedIndex: 1);
        var (popup, position) = Locate(comboBox.ContainerFromIndex(3)!);

        popup.MouseDown(position, MouseButton.Left);
        popup.MouseUp(new Point(-5, -5), MouseButton.Left);

        comboBox.SelectedIndex.ShouldBe(1);
        window.Close();
    });

    private static (Window Window, LauncherComboBox ComboBox) ShowComboBox(int selectedIndex)
    {
        var comboBox = new LauncherComboBox { ItemsSource = new[] { "A", "B", "C", "D" }, SelectedIndex = selectedIndex };
        var window = new Window { Width = 400, Height = 400, Content = comboBox };
        window.Show();
        comboBox.Focus();
        return (window, comboBox);
    }

    private static List<int> RecordSelections(LauncherComboBox comboBox)
    {
        var selections = new List<int>();
        comboBox.SelectionChanged += (_, _) => selections.Add(comboBox.SelectedIndex);
        return selections;
    }

    private static void Open(LauncherComboBox comboBox, int focusedIndex)
    {
        comboBox.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        comboBox.ContainerFromIndex(focusedIndex)!.Focus();
    }

    private static (TopLevel TopLevel, Point Position) Locate(Control control)
    {
        var topLevel = TopLevel.GetTopLevel(control).ShouldNotBeNull();
        return (topLevel, control.TranslatePoint(new Point(5, 5), topLevel).ShouldNotBeNull());
    }

    private static void Click(Control control, MouseButton button, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        var (topLevel, position) = Locate(control);
        topLevel.MouseDown(position, button, modifiers);
        topLevel.MouseUp(position, button, modifiers);
    }

    private static void Press(Window window, Key key, RawInputModifiers modifiers = RawInputModifiers.None) => window.KeyPress(key, modifiers, PhysicalKey.None, null);
}
