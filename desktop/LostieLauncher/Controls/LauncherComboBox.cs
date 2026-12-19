using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace LostieLauncher.Controls;

public sealed class LauncherComboBox : ComboBox
{
    protected override Type StyleKeyOverride => typeof(ComboBox);

    public override bool UpdateSelectionFromEvent(Control container, RoutedEventArgs eventArgs)
    {
        if (!ConfirmsSelection(container, eventArgs)) return false;

        SelectedIndex = IndexFromContainer(container);
        SetCurrentValue(IsDropDownOpenProperty, false);
        eventArgs.Handled = true;
        return true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Space) return;

        if (IsDropDownOpen || e.KeyModifiers.HasFlag(KeyModifiers.Alt) || SelectionAfter(e.Key) is not { } index)
        {
            base.OnKeyDown(e);
            e.Handled |= IsDropDownOpen && e.Key == Key.F4;
            return;
        }

        SelectedIndex = index;
        e.Handled = true;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (e.Properties.IsLeftButtonPressed) base.OnPointerPressed(e);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (IsDropDownOpen) (e.Source as Visual)?.FindAncestorOfType<ComboBoxItem>(includeSelf: true)?.Focus();
    }

    private bool ConfirmsSelection(Control container, RoutedEventArgs eventArgs) => eventArgs switch
    {
        KeyEventArgs key => key.Key == Key.Enter || TogglesDropDown(key),
        PointerEventArgs pointer => pointer.Properties.PointerUpdateKind == PointerUpdateKind.LeftButtonReleased && ShouldTriggerSelection(container, pointer),
        _ => false
    };

    private int? SelectionAfter(Key key) => key switch
    {
        Key.Left => Math.Max(SelectedIndex - 1, 0),
        Key.Right => Math.Min(SelectedIndex + 1, ItemCount - 1),
        Key.Home => 0,
        Key.End => ItemCount - 1,
        _ => null
    };

    private static bool TogglesDropDown(KeyEventArgs e) => e.KeyModifiers.HasFlag(KeyModifiers.Alt) ? e.Key is Key.Up or Key.Down : e.Key == Key.F4;
}
