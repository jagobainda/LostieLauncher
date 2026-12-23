using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using LostieLauncher.Models;
using LostieLauncher.Views;

namespace LostieLauncher.Tests.Views;

[Collection(AvaloniaCollection.Name)]
public class ScrollBarFocusTests(AvaloniaApplicationFixture fixture)
{
    [Fact]
    public Task Press_OnTheContentOfAScrollViewer_MovesTheFocusToItAsInWpf() => WithScroller(() => new TextBlock { Text = "Text" }, (window, scroller, button, text) =>
    {
        Click(window, text);

        scroller.IsFocused.ShouldBeTrue();
        Press(window, Key.Tab);
        button.IsFocused.ShouldBeTrue();
        Press(window, Key.Tab);
        button.IsFocused.ShouldBeTrue();
    });

    [Fact]
    public Task Press_OnAListInsideAScrollViewer_FocusesTheScrollViewerAsInWpf() => fixture.Dispatch(() =>
    {
        TestData.SettingsViewModel();
        var card = new Border { Height = 50, Background = Brushes.Gray };
        var list = new ItemsControl { Focusable = true, Items = { card } };
        var scroller = new ScrollViewer { Content = list };
        var window = ThemedWindow.Create(scroller, AppTheme.Volcarona);
        window.KeepFocusWhenScrolling();
        window.Show();

        Click(window, card);

        scroller.IsFocused.ShouldBeTrue();
        window.Close();
    });

    [Theory]
    [InlineData(MouseButton.Right)]
    [InlineData(MouseButton.Middle)]
    public Task Press_WithAnotherButton_KeepsTheFocus(MouseButton mouseButton) => WithScroller(() => new TextBlock { Text = "Text" }, (window, _, button, text) =>
    {
        Click(window, text, mouseButton);

        button.IsFocused.ShouldBeTrue();
    });

    [Fact]
    public Task Press_OnTheScrollBar_ScrollsAndKeepsTheFocus() => WithScroller(() => new TextBlock { Text = "Text" }, (window, scroller, button, _) =>
    {
        var bar = scroller.GetVisualDescendants().OfType<ScrollBar>().Single();

        Click(window, bar);

        scroller.Offset.Y.ShouldBeGreaterThan(0);
        button.IsFocused.ShouldBeTrue();
    });

    [Theory]
    [InlineData(null)]
    [InlineData("DialogTextInputStyle")]
    public Task Press_OnATextBoxInsideAScrollViewer_FocusesTheTextBox(string? theme) => WithScroller(() => new TextBox { Width = 100, Text = "Text" }, (window, _, _, textBox) =>
    {
        if (theme is not null) textBox.Theme = (ControlTheme)window.FindResource(theme)!;
        window.UpdateLayout();

        Click(window, textBox.GetVisualDescendants().OfType<TextPresenter>().Single());

        textBox.IsFocused.ShouldBeTrue();
    });

    private Task WithScroller(Func<Control> createContent, Action<Window, ScrollViewer, Button, Control> act) => fixture.Dispatch(() =>
    {
        TestData.SettingsViewModel();
        var button = new Button { Height = 30 };
        var content = createContent();
        var scroller = new ScrollViewer { Height = 200, Content = new StackPanel { Children = { button, content, new Border { Height = 600 } } } };
        var window = ThemedWindow.Create(scroller, AppTheme.Volcarona);
        window.KeepFocusWhenScrolling();
        window.Show();
        button.Focus();

        act(window, scroller, button, content);

        window.Close();
    });

    private static void Click(Window window, Control target, MouseButton button = MouseButton.Left)
    {
        var point = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height * 0.9), window)!.Value;
        window.MouseMove(point);
        window.MouseDown(point, button);
        window.MouseUp(point, button);
    }

    private static void Press(Window window, Key key)
    {
        window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
        window.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null);
    }
}
