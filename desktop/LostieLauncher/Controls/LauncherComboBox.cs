using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using System.Diagnostics;

namespace LostieLauncher.Controls;

public sealed class LauncherComboBox : ComboBox
{
    private static readonly TimeSpan SearchTimeout = TimeSpan.FromSeconds(1);

    private string _search = string.Empty;
    private int _searchedIndex;
    private long _searchedAt;

    static LauncherComboBox() => ItemsPanelProperty.OverrideDefaultValue<LauncherComboBox>(new FuncTemplate<Panel?>(() => new ItemScrollPanel()));

    public LauncherComboBox()
    {
        DropDownOpened += (_, _) => ScrollPanel?.FirstVisible = SelectedIndex;
        AddHandler(KeyDownEvent, MoveOnePage, RoutingStrategies.Tunnel);
    }

    private ItemScrollPanel? ScrollPanel => ItemsPanelRoot as ItemScrollPanel;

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

    protected override void OnTextInput(TextInputEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Text) || Search(e.Text) is not { } index) return;

        if (IsDropDownOpen) ContainerFromIndex(index)?.Focus();
        else SelectedIndex = index;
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

    private void MoveOnePage(object? sender, KeyEventArgs e)
    {
        if (!IsDropDownOpen || PageTarget(e.Key) is not { } index) return;

        ContainerFromIndex(index)?.Focus();
        e.Handled = true;
    }

    private int? PageTarget(Key key)
    {
        if (ScrollPanel is not { } panel) return null;

        var focused = panel.Children.ToList().FindIndex(item => item.IsFocused);
        return key switch
        {
            Key.PageDown => focused < panel.LastVisible ? panel.LastVisible : Math.Min(panel.LastVisible + (int)panel.Viewport.Height, ItemCount - 1),
            Key.PageUp => focused > panel.FirstVisible ? panel.FirstVisible : Math.Max(panel.FirstVisible - (int)panel.Viewport.Height, 0),
            _ => null
        };
    }

    private int? Search(string typed)
    {
        if (Stopwatch.GetElapsedTime(_searchedAt) > SearchTimeout) (_search, _searchedIndex) = (string.Empty, 0);

        var candidates = Enumerable.Range(0, ItemCount).Select(i => (int?)((_searchedIndex + i) % ItemCount)).ToList();
        var match = candidates.FirstOrDefault(i => StartsWith(i, _search + typed));
        if (match is not null) _search += typed;
        else if (_search.EndsWith(typed, StringComparison.CurrentCultureIgnoreCase)) match = candidates.Skip(1).FirstOrDefault(i => StartsWith(i, _search));

        if (_search.Length > 0) _searchedAt = Stopwatch.GetTimestamp();
        _searchedIndex = match ?? _searchedIndex;
        return match;
    }

    private bool StartsWith(int? index, string text) => ItemsView[index!.Value]?.ToString()?.StartsWith(text, StringComparison.CurrentCultureIgnoreCase) == true;

    private static bool TogglesDropDown(KeyEventArgs e) => e.KeyModifiers.HasFlag(KeyModifiers.Alt) ? e.Key is Key.Up or Key.Down : e.Key == Key.F4;
}
