using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace LostieLauncher.Controls;

public sealed class LauncherProgressBar : ProgressBar
{
    private const double GlowSpeed = 200;
    private static readonly TimeSpan GlowPause = TimeSpan.FromSeconds(1);

    private readonly TranslateTransform _glowOffset = new();
    private Control? _glow;
    private bool _isSweeping;
    private bool _isFrameRequested;
    private double _sweepLength;
    private double _sweepFrom;
    private TimeSpan? _sweepStart;

    protected override Type StyleKeyOverride => typeof(ProgressBar);

    internal static double GlowOffset(double length, double glowWidth, double from, TimeSpan elapsed)
    {
        var start = -glowWidth;
        var end = length + glowWidth;
        var travel = TimeSpan.FromSeconds((int)(end - start) / GlowSpeed);
        var lead = from > start && from < end - 1 ? TimeSpan.FromSeconds((from - start) / GlowSpeed) : TimeSpan.Zero;
        var position = (elapsed + lead).Ticks % (travel + GlowPause).Ticks;
        return position < travel.Ticks ? start + (end - start) * position / travel.Ticks : end;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _glow = e.NameScope.Find<Control>("PART_GlowRect");
        _glow?.RenderTransform = _glowOffset;
        RestartGlow();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        RestartGlow();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        RestartGlow();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsIndeterminateProperty || change.Property == ValueProperty
            || (change.Property == BoundsProperty && change.GetOldValue<Rect>().Width != Bounds.Width))
            RestartGlow();
    }

    private void RestartGlow()
    {
        _isSweeping = _glow is { Width: > 0 } && IsIndeterminate && Bounds.Width > 0 && TopLevel.GetTopLevel(this) is not null;
        _sweepLength = Bounds.Width;
        _sweepFrom = _glowOffset.X;
        _sweepStart = null;

        if (!_isSweeping) _glowOffset.X = 0;
        else RequestFrame();
    }

    private void RequestFrame()
    {
        if (_isFrameRequested || TopLevel.GetTopLevel(this) is not { } topLevel) return;

        _isFrameRequested = true;
        topLevel.RequestAnimationFrame(Sweep);
    }

    private void Sweep(TimeSpan time)
    {
        _isFrameRequested = false;
        if (!_isSweeping || _glow is null) return;

        _sweepStart ??= time;
        _glowOffset.X = GlowOffset(_sweepLength, _glow.Width, _sweepFrom, time - _sweepStart.Value);
        RequestFrame();
    }
}
