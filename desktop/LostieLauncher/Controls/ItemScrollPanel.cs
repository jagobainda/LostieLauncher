using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace LostieLauncher.Controls;

public sealed class ItemScrollPanel : StackPanel, ILogicalScrollable
{
    private const int ItemsPerWheelNotch = 3;

    private int _visibleCount;
    private int _firstVisible;

    public event EventHandler? ScrollInvalidated;

    public bool CanHorizontallyScroll { get; set; }

    public bool CanVerticallyScroll { get; set; }

    public bool IsLogicalScrollEnabled => true;

    public Size ScrollSize => new(0, ItemsPerWheelNotch);

    public Size PageScrollSize => Viewport;

    public Size Extent => new(0, Children.Count);

    public Size Viewport => new(0, _visibleCount);

    public Vector Offset
    {
        get => new(0, _firstVisible);
        set => FirstVisible = (int)Math.Round(value.Y);
    }

    internal int FirstVisible
    {
        get => _firstVisible;
        set
        {
            var first = Math.Clamp(value, 0, Children.Count - _visibleCount);
            if (first == _firstVisible) return;

            _firstVisible = first;
            InvalidateArrange();
            RaiseScrollInvalidated(EventArgs.Empty);
        }
    }

    internal int LastVisible => _firstVisible + _visibleCount - 1;

    public bool BringIntoView(Control target, Rect targetRect)
    {
        var index = Children.IndexOf(Children.FirstOrDefault(item => item == target || item.IsVisualAncestorOf(target))!);
        if (index < 0) return false;

        if (index < FirstVisible) FirstVisible = index;
        else if (index > LastVisible) FirstVisible = index - _visibleCount + 1;
        return true;
    }

    Control? ILogicalScrollable.GetControlInDirection(NavigationDirection direction, Control? from) => GetControlInDirection(direction, from) as Control;

    public void RaiseScrollInvalidated(EventArgs e) => ScrollInvalidated?.Invoke(this, e);

    protected override Size MeasureOverride(Size availableSize)
    {
        var size = base.MeasureOverride(availableSize);
        var height = 0d;
        _visibleCount = Children.TakeWhile(item => (height += item.DesiredSize.Height) <= availableSize.Height).Count();
        _firstVisible = Math.Clamp(_firstVisible, 0, Children.Count - _visibleCount);
        RaiseScrollInvalidated(EventArgs.Empty);
        return size.Constrain(availableSize);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var y = -Children.Take(_firstVisible).Sum(item => item.DesiredSize.Height);
        foreach (var item in Children)
        {
            item.Arrange(new Rect(0, y, finalSize.Width, item.DesiredSize.Height));
            y += item.DesiredSize.Height;
        }

        return finalSize;
    }
}
