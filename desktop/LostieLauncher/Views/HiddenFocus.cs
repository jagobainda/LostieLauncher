using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace LostieLauncher.Views;

internal static class HiddenFocus
{
    internal static void MoveFocusOutOfHiddenControls(this Window window) => window.LostFocus += MoveFocusToAncestor;

    private static void MoveFocusToAncestor(object? sender, FocusChangedEventArgs e)
    {
        if (e.NewFocusedElement is not null || e.Source is not Control focused || TopLevel.GetTopLevel(focused) is null || CanHoldFocus(focused)) return;

        focused.GetVisualAncestors().OfType<Control>().FirstOrDefault(control => control != sender && CanHoldFocus(control))?.Focus();
    }

    private static bool CanHoldFocus(Control control) => control.Focusable && control.IsEffectivelyVisible && control.IsEffectivelyEnabled;
}
