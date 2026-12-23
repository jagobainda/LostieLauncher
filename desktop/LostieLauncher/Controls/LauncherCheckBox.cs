using Avalonia.Controls;
using Avalonia.Input;

namespace LostieLauncher.Controls;

public sealed class LauncherCheckBox : CheckBox
{
    protected override Type StyleKeyOverride => typeof(CheckBox);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Enter) return;

        if (StateFor(e.Key) is { } isChecked)
        {
            SetCurrentValue(IsCheckedProperty, isChecked);
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    private static bool? StateFor(Key key) => key switch
    {
        Key.OemPlus or Key.Add => true,
        Key.OemMinus or Key.Subtract => false,
        _ => null
    };
}
