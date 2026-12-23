using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using System.Text.RegularExpressions;

namespace LostieLauncher.Controls;

public sealed partial class LauncherTextBox : TextBox
{
    private TextPresenter? _presenter;

    protected override Type StyleKeyOverride => typeof(TextBox);

    public LauncherTextBox() => ContextRequested += PrepareContextMenu;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _presenter = e.NameScope.Find<TextPresenter>("PART_TextPresenter");
    }

    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        var (start, end) = (SelectionStart, SelectionEnd);

        ClearValue(CaretBlinkIntervalProperty);
        base.OnGotFocus(e);

        (SelectionStart, SelectionEnd) = (start, end);
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);

        if (ContextFlyout is not { IsOpen: true }) return;

        CaretBlinkInterval = TimeSpan.Zero;
        _presenter?.ShowSelectionHighlight = true;
        _presenter?.ShowCaret();
    }

    internal void OnContextMenuClosed()
    {
        if (IsFocused) return;

        ClearValue(CaretBlinkIntervalProperty);
        _presenter?.ShowSelectionHighlight = IsInactiveSelectionHighlightEnabled;
        _presenter?.HideCaret();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key is Key.Left or Key.Right && e.KeyModifiers is KeyModifiers.Control or (KeyModifiers.Control | KeyModifiers.Shift))
        {
            MoveByWord(e.Key == Key.Right, e.KeyModifiers.HasFlag(KeyModifiers.Shift));
            e.Handled = true;
            return;
        }

        if (e.Key is Key.Up or Key.Down or Key.PageUp or Key.PageDown && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            if (e.Key is Key.Up or Key.Down) MoveToAnEnd(e.Key == Key.Down, e.KeyModifiers.HasFlag(KeyModifiers.Shift));
            e.Handled = true;
            return;
        }

        if (e.Key is Key.Back or Key.Delete && e.KeyModifiers == KeyModifiers.Control && !IsReadOnly && SelectionStart == SelectionEnd)
            MoveByWord(e.Key == Key.Delete, extendSelection: true);

        base.OnKeyDown(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == TextProperty && IsReadOnly) CaretIndex = SelectionStart = SelectionEnd = 0;
    }

    private void PrepareContextMenu(object? sender, ContextRequestedEventArgs e)
    {
        if (_presenter is null) return;

        var (start, end) = (Math.Min(SelectionStart, SelectionEnd), Math.Max(SelectionStart, SelectionEnd));
        var menuPosition = default(Point);

        if (e.TryGetPosition(_presenter, out var pointer))
        {
            Focus();
            if (!_presenter.TextLayout.HitTestTextRange(start, end - start).Any(selected => selected.Contains(pointer)))
            {
                if (!IsReadOnly) CaretIndex = SelectionStart = SelectionEnd = _presenter.TextLayout.HitTestPoint(pointer).TextPosition;
                e.Handled = IsReadOnly;
            }
        }
        else if (_presenter.TranslatePoint(_presenter.TextLayout.HitTestTextPosition(start).BottomLeft, this) is { } position)
        {
            var visible = new Rect(Bounds.Size).Deflate(Padding).Deflate(_presenter.Margin);
            menuPosition = new Point(Math.Clamp(position.X, visible.X, visible.Right - 1), Math.Clamp(position.Y, visible.Y, visible.Bottom - 1));
        }

        if (ContextFlyout is PopupFlyoutBase menu) (menu.HorizontalOffset, menu.VerticalOffset) = (menuPosition.X, menuPosition.Y);
    }

    private void MoveToAnEnd(bool forward, bool extendSelection)
    {
        SelectionEnd = forward ? (Text ?? "").Length : 0;
        if (!extendSelection) SelectionStart = SelectionEnd;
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
