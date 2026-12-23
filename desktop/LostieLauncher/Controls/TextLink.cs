using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Rendering;

namespace LostieLauncher.Controls;

public sealed class TextLink : Button, ICustomHitTest
{
    private const uint ActivateApplicationMessage = 0x001C;

    private static readonly DashStyle Dotted = new([1, 2], 0);
    private Rect[] _lines = [];
    private Rect[] _linesAtToolTipOpening = [];
    private TopLevel? _toolTipWindow;

    static TextLink()
    {
        AffectsRender<TextLink>(BorderBrushProperty);
        PointerEnteredEvent.AddClassHandler<Control>((entered, _) => GiveWayToToolTipOf(entered));
    }

    internal int Start { get; init; }

    internal int Length { get; init; }

    public bool HitTest(Point point) => _lines.Any(line => line.Contains(point));

    public override void Render(DrawingContext context)
    {
        foreach (var line in _lines) context.DrawRectangle(new Pen(BorderBrush, dashStyle: Dotted), line.Deflate(0.5));
    }

    internal void ArrangeOver(IReadOnlyCollection<Rect> lines)
    {
        var area = lines.Aggregate(default(Rect), (whole, line) => whole.Union(line));
        _lines = [.. lines.Select(line => line.Translate(-area.Position))];
        Arrange(area);
        InvalidateVisual();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key != Key.Space) base.OnKeyDown(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property != ToolTip.IsOpenProperty) return;

        if (change.GetNewValue<bool>()) KeepToolTipWhileNear();
        else ReleaseToolTip();
    }

    private static void GiveWayToToolTipOf(Control entered)
    {
        if (ToolTip.GetTip(entered) is not null && !ToolTip.GetIsOpen(entered)) TopLevel.GetTopLevel(entered)?.ClearValue(ToolTip.ServiceEnabledProperty);
    }

    private void KeepToolTipWhileNear()
    {
        if (TopLevel.GetTopLevel(this) is not { } window) return;

        var origin = (Vector)this.TranslatePoint(default, window)!;
        _linesAtToolTipOpening = [.. _lines.Select(line => line.Translate(origin))];
        _toolTipWindow = window;
        ToolTip.SetServiceEnabled(window, false);
        window.AddHandler(PointerMovedEvent, ReleaseToolTipWhenFar, RoutingStrategies.Tunnel);
        Win32Properties.AddWndProcHookCallback(window, CloseToolTipWithApplication);
    }

    private void ReleaseToolTipWhenFar(object? sender, PointerEventArgs e)
    {
        if (sender is TopLevel window && !IsNearToolTip(window, e.GetPosition(window))) ReleaseToolTip();
    }

    internal nint CloseToolTipWithApplication(nint window, uint message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == ActivateApplicationMessage && wParam == 0) ToolTip.SetIsOpen(this, false);
        return 0;
    }

    private void ReleaseToolTip()
    {
        if (_toolTipWindow is not { } window) return;

        _toolTipWindow = null;
        window.RemoveHandler(PointerMovedEvent, ReleaseToolTipWhenFar);
        Win32Properties.RemoveWndProcHookCallback(window, CloseToolTipWithApplication);
        window.ClearValue(ToolTip.ServiceEnabledProperty);
    }

    private bool IsNearToolTip(TopLevel window, Point pointer)
    {
        var toolTip = (ToolTip)ToolTip.GetTip(this)!;
        var toolTipArea = new Rect(window.PointToClient(toolTip.PointToScreen(default)), toolTip.Bounds.Size);
        var directions = _linesAtToolTipOpening.Append(toolTipArea)
            .SelectMany(area => new[] { area.TopLeft, area.TopRight, area.BottomLeft, area.BottomRight })
            .Select(corner => Math.Atan2(corner.Y - pointer.Y, corner.X - pointer.X))
            .Order()
            .ToList();

        return directions.Zip(directions.Skip(1).Append(directions[0] + Math.Tau), (current, next) => next - current).All(gap => gap <= Math.PI);
    }
}
