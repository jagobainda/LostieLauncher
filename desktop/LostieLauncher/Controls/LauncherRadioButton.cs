using Avalonia.Controls;
using Avalonia.Input;

namespace LostieLauncher.Controls;

public sealed class LauncherRadioButton : RadioButton
{
    protected override Type StyleKeyOverride => typeof(RadioButton);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key != Key.Enter) base.OnKeyDown(e);
    }
}
