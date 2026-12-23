using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace LostieLauncher.Views;

internal static class ArrowNavigation
{
    internal static void EnableArrowNavigation(this Window window)
    {
        window.AddHandler(InputElement.KeyDownEvent, IgnoreArrow, RoutingStrategies.Tunnel);
        window.KeyDown += MoveFocus;
        window.KeyDown += ScrollToAnEnd;
    }

    private static void IgnoreArrow(object? sender, KeyEventArgs e) =>
        e.Handled |= IsArrow(e.Key) && (e.Source == sender || (e.KeyModifiers.HasFlag(KeyModifiers.Alt) && e.Source is not (ComboBox or ComboBoxItem)));

    private static void MoveFocus(object? sender, KeyEventArgs e)
    {
        if (!IsArrow(e.Key) || e.Source is not Control focused) return;

        e.Handled = true;
        if (focused is TextBox or ComboBox) return;

        if (focused.FindAncestorOfType<ScrollViewer>() is { } scroller) ScrollOneLine(scroller, e.Key);
        else FindNext((Window)sender!, focused, e.Key)?.Focus(NavigationMethod.Directional, e.KeyModifiers);
    }

    private static void ScrollToAnEnd(object? sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Home or Key.End) || !e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.Source is not Control focused || focused is TextBox) return;
        if (focused.FindAncestorOfType<ScrollViewer>(includeSelf: true) is not { } scroller) return;

        if (e.Key == Key.Home) scroller.ScrollToHome();
        else scroller.ScrollToEnd();
        e.Handled = true;
    }

    private static void ScrollOneLine(ScrollViewer scroller, Key key)
    {
        if (key == Key.Up) scroller.LineUp();
        else if (key == Key.Down) scroller.LineDown();
    }

    private static Control? FindNext(Window window, Control focused, Key key)
    {
        var origin = AreaTowards(key, focused, window);
        var searched = new HashSet<(Control?, Control)>();
        return Search(focused, window);

        Control? Search(Control? source, Control container)
        {
            if (!searched.Add((source, container))) return null;

            var start = AreaTowards(key, source ?? container, window);
            var next = window.GetVisualDescendants().OfType<Control>()
                .Where(control => control != source && control.IsEffectivelyVisible && (control is ScrollViewer || IsTabStop(control)) && ContainerOf(control) == container)
                .Select(control => (Control: control, Area: AreaTowards(key, control, window)))
                .Where(target => source is null || target.Area.Left >= start.Right || (IsAligned(target.Area) && target.Area.Left > start.Left))
                .OrderBy(target => IsAligned(target.Area) ? target.Area.Left - start.Left : DistanceTo(target.Area))
                .ThenBy(target => DistanceTo(target.Area))
                .FirstOrDefault().Control;

            if (next is ScrollViewer) return Search(null, next);
            if (next is not null) return next;
            return container == window ? Search(null, window) : Search(container, ContainerOf(container));

            double DistanceTo(Rect area) => Point.Distance(new Point(start.Left, origin.Top), area.TopLeft);
        }

        Control ContainerOf(Control control) => control.FindAncestorOfType<ScrollViewer>() ?? (Control)window;

        bool IsAligned(Rect area) => area.Bottom > origin.Top && area.Top < origin.Bottom;
    }

    private static Rect AreaTowards(Key key, Control control, Window window)
    {
        var area = new Rect(control.Bounds.Size).TransformToAABB(control.TransformToVisual(window)!.Value).Deflate(0.5);
        return key switch
        {
            Key.Left => new Rect(-area.Right, area.Top, area.Width, area.Height),
            Key.Up => new Rect(-area.Bottom, area.Left, area.Height, area.Width),
            Key.Down => new Rect(area.Top, area.Left, area.Height, area.Width),
            _ => area
        };
    }

    private static bool IsTabStop(Control control) =>
        control.Focusable && KeyboardNavigation.GetIsTabStop(control) && control.IsEffectivelyEnabled;

    private static bool IsArrow(Key key) => key is Key.Left or Key.Right or Key.Up or Key.Down;
}
