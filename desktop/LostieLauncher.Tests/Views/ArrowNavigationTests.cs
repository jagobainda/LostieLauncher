using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using LostieLauncher.Views;

namespace LostieLauncher.Tests.Views;

[Collection(AvaloniaCollection.Name)]
public class ArrowNavigationTests(AvaloniaApplicationFixture fixture)
{
    [Fact]
    public Task Arrow_TowardsADisabledButton_SkipsIt() => fixture.Dispatch(() =>
    {
        var first = new Button { Height = 30 };
        var last = new Button { Height = 30 };

        FocusAfterDown(first, new Button { Height = 30, IsEnabled = false }, last).ShouldBe(last);
    });

    [Fact]
    public Task Arrow_WithoutAnyReachableControl_KeepsTheFocus() => fixture.Dispatch(() =>
    {
        var content = new ContentControl { Height = 30, Focusable = true, IsTabStop = false };

        FocusAfterDown(content, new ScrollViewer { Height = 30 }).ShouldBe(content);
    });

    [Fact]
    public Task Arrow_MovingTheFocus_ShowsTheFocusIndicator() => fixture.Dispatch(() =>
    {
        var first = new Button { Height = 30 };
        var last = new Button { Height = 30 };
        var wasIndicated = false;
        last.Classes.CollectionChanged += (_, _) => wasIndicated |= last.Classes.Contains(":focus-visible");

        FocusAfterDown(first, last).ShouldBe(last);

        wasIndicated.ShouldBeTrue();
    });

    [Theory]
    [InlineData(Key.End, RawInputModifiers.Control, true)]
    [InlineData(Key.End, RawInputModifiers.Control | RawInputModifiers.Shift, true)]
    [InlineData(Key.End, RawInputModifiers.None, false)]
    public Task End_InsideAScrollViewer_OnlyScrollsWithControlAsInWpf(Key key, RawInputModifiers modifiers, bool scrolls) => fixture.Dispatch(() =>
    {
        var button = new Button { Height = 30 };
        var scroller = new ScrollViewer { Content = new StackPanel { Children = { button, new Border { Height = 600 } } } };
        var window = new Window { Content = scroller, Width = 200, Height = 200 };
        window.EnableArrowNavigation();
        window.Show();
        button.Focus();

        window.KeyPress(key, modifiers, PhysicalKey.None, null);
        var afterEnd = scroller.Offset.Y;
        window.KeyPress(Key.Home, RawInputModifiers.Control, PhysicalKey.None, null);

        afterEnd.ShouldBe(scrolls ? scroller.Extent.Height - scroller.Viewport.Height : 0);
        (scroller.Offset.Y, button.IsFocused).ShouldBe((0, true));
        window.Close();
    });

    private static IInputElement? FocusAfterDown(Control focused, params Control[] others)
    {
        var panel = new StackPanel();
        panel.Children.Add(focused);
        panel.Children.AddRange(others);
        var window = new Window { Content = panel, Width = 200, Height = 200 };
        window.EnableArrowNavigation();
        window.Show();
        focused.Focus();

        window.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.None, null);

        var result = window.FocusManager!.GetFocusedElement();
        window.Close();
        return result;
    }
}
