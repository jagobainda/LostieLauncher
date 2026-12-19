using Avalonia.Controls;
using Avalonia.Input;

namespace LostieLauncher.Controls;

public sealed class LauncherTextBox : TextBox
{
    protected override Type StyleKeyOverride => typeof(TextBox);

    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        var (start, end) = (SelectionStart, SelectionEnd);

        base.OnGotFocus(e);

        (SelectionStart, SelectionEnd) = (start, end);
    }
}
