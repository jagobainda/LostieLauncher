using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace LostieLauncher.Views;

internal static class ScrollBarFocus
{
    internal static void KeepFocusWhenScrolling(this Window window) => window.AddHandler(InputElement.GettingFocusEvent, FocusOnlyTheScrollViewer);

    private static void FocusOnlyTheScrollViewer(object? sender, FocusChangingEventArgs e)
    {
        if (e.NavigationMethod != NavigationMethod.Pointer) return;

        if (e.NewFocusedElement is ScrollViewer scroller && scroller.GetVisualDescendants().OfType<ScrollBar>().Any(bar => bar.IsPointerOver)) e.TryCancel();
        else if (e.NewFocusedElement is ItemsControl items and not SelectingItemsControl && items.FindAncestorOfType<ScrollViewer>() is { } list) e.TrySetNewFocusedElement(list);
    }
}
