using Avalonia.Controls;
using Avalonia.Input;
using System.Text.RegularExpressions;

namespace LostieLauncher.Controls;

public sealed partial class LauncherTextBox : TextBox
{
    protected override Type StyleKeyOverride => typeof(TextBox);

    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        var (start, end) = (SelectionStart, SelectionEnd);

        base.OnGotFocus(e);

        (SelectionStart, SelectionEnd) = (start, end);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key is Key.Left or Key.Right && e.KeyModifiers is KeyModifiers.Control or (KeyModifiers.Control | KeyModifiers.Shift))
        {
            MoveByWord(e.Key == Key.Right, e.KeyModifiers.HasFlag(KeyModifiers.Shift));
            e.Handled = true;
            return;
        }

        if (e.Key is Key.Back or Key.Delete && e.KeyModifiers == KeyModifiers.Control && !IsReadOnly && SelectionStart == SelectionEnd)
            MoveByWord(e.Key == Key.Delete, extendSelection: true);

        base.OnKeyDown(e);
    }

    private void MoveByWord(bool forward, bool extendSelection)
    {
        var from = SelectionEnd;
        if (!extendSelection && SelectionStart != SelectionEnd)
            from = forward ? Math.Max(SelectionStart, SelectionEnd) - 1 : Math.Min(SelectionStart, SelectionEnd) + 1;

        var text = Text ?? "";
        var wordStarts = PasswordChar == default ? Words().Matches(text).Select(word => word.Index) : [0];
        SelectionEnd = forward
            ? wordStarts.FirstOrDefault(start => start > from, text.Length)
            : wordStarts.LastOrDefault(start => start < from);
        if (!extendSelection) SelectionStart = SelectionEnd;
    }

    [GeneratedRegex(@"[\p{L}\p{Nd}]+(['’][\p{L}\p{Nd}]+)*|[^\p{L}\p{Nd}\s]+")]
    private static partial Regex Words();
}
