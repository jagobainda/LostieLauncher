using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using CommunityToolkit.Mvvm.Input;
using LostieLauncher.Utils;

namespace LostieLauncher.Tests.Utils;

[Collection(AvaloniaCollection.Name)]
public class KeyboardShortcutsTests(AvaloniaApplicationFixture fixture)
{
    [Fact]
    public Task Bind_WhenNoControlHandlesTheKey_RunsTheAction() => fixture.Dispatch(() =>
    {
        var ran = false;
        var window = new Window { Content = new TextBlock() };
        KeyboardShortcuts.Bind(window, Key.Escape, KeyModifiers.None, () => ran = true);
        window.Show();

        Press(window, Key.Escape, RawInputModifiers.None);

        ran.ShouldBeTrue();
        window.Close();
    });

    [Fact]
    public Task Bind_WhenEnterIsPressedOnAFocusedButton_ClicksTheButtonWithoutRunningTheShortcut() => fixture.Dispatch(() =>
    {
        var confirmed = false;
        var clicked = false;
        var button = new Button { Content = "Cancel" };
        button.Click += (_, _) => clicked = true;
        var window = new Window { Content = button };
        KeyboardShortcuts.RegisterDialog(window, onConfirm: () => confirmed = true);
        window.Show();
        button.Focus();

        Press(window, Key.Enter, RawInputModifiers.None);

        clicked.ShouldBeTrue();
        confirmed.ShouldBeFalse();
        window.Close();
    });

    [Fact]
    public Task Bind_WhenEscapeIsPressedWithAComboBoxOpen_OnlyClosesTheDropDown() => fixture.Dispatch(() =>
    {
        var cancelled = false;
        var comboBox = new ComboBox { ItemsSource = new[] { "Esp", "Eng" } };
        var window = new Window { Content = comboBox };
        KeyboardShortcuts.Bind(window, Key.Escape, KeyModifiers.None, () => cancelled = true);
        window.Show();
        comboBox.Focus();
        comboBox.IsDropDownOpen = true;

        Press(window, Key.Escape, RawInputModifiers.None);

        comboBox.IsDropDownOpen.ShouldBeFalse();
        cancelled.ShouldBeFalse();
        window.Close();
    });

    [Fact]
    public Task BindCommand_RunsOnlyForTheExactModifiers() => fixture.Dispatch(() =>
    {
        var executions = 0;
        var window = new Window { Content = new TextBlock() };
        KeyboardShortcuts.BindCommand(window, Key.D1, KeyModifiers.Alt, new RelayCommand(() => executions++));
        window.Show();

        Press(window, Key.D1, RawInputModifiers.None);
        Press(window, Key.D1, RawInputModifiers.Alt | RawInputModifiers.Shift);
        Press(window, Key.D1, RawInputModifiers.Alt);

        executions.ShouldBe(1);
        window.Close();
    });

    private static void Press(Window window, Key key, RawInputModifiers modifiers)
    {
        window.KeyPress(key, modifiers, PhysicalKey.None, null);
        window.KeyRelease(key, modifiers, PhysicalKey.None, null);
    }
}
