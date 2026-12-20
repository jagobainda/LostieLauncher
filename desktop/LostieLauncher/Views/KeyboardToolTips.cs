using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using System.Diagnostics;

namespace LostieLauncher.Views;

internal static class KeyboardToolTips
{
    private static readonly DispatcherTimer Pending = CreatePending();
    private static Control? _owner;
    private static bool _keyboardWasLastUsed;
    private static long _lastClosed;

    internal static void EnableKeyboardToolTips(this Window window)
    {
        window.GotFocus += (_, e) => Begin(e.Source as Control);
        window.LostFocus += (_, e) =>
        {
            if (e.Source == _owner) Close();
        };
        window.KeyUp += (_, e) =>
        {
            if (e.Key is Key.LeftCtrl or Key.RightCtrl && _owner is not null && ToolTip.GetIsOpen(_owner)) Close();
        };
        window.AddHandler(InputElement.KeyDownEvent, (_, _) => _keyboardWasLastUsed = true, RoutingStrategies.Tunnel);
        window.AddHandler(InputElement.PointerMovedEvent, (_, _) => _keyboardWasLastUsed = false, RoutingStrategies.Tunnel);
        window.AddHandler(InputElement.PointerPressedEvent, (_, _) =>
        {
            _keyboardWasLastUsed = false;
            Close();
        }, RoutingStrategies.Tunnel);
    }

    private static DispatcherTimer CreatePending()
    {
        var timer = new DispatcherTimer();
        timer.Tick += (_, _) => Open();
        return timer;
    }

    private static void Begin(Control? focused)
    {
        if (!_keyboardWasLastUsed || focused is null || ToolTip.GetTip(focused) is null) return;

        _owner = focused;
        if (Stopwatch.GetElapsedTime(_lastClosed).TotalMilliseconds < ToolTip.GetBetweenShowDelay(focused))
        {
            Open();
            return;
        }

        Pending.Interval = TimeSpan.FromMilliseconds(ToolTip.GetShowDelay(focused));
        Pending.Start();
    }

    private static void Open()
    {
        Pending.Stop();
        ToolTip.SetPlacement(_owner!, PlacementMode.BottomEdgeAlignedLeft);
        ToolTip.SetVerticalOffset(_owner!, 0);
        ToolTip.SetIsOpen(_owner!, true);
    }

    private static void Close()
    {
        Pending.Stop();
        if (_owner is null) return;

        if (ToolTip.GetIsOpen(_owner)) _lastClosed = Stopwatch.GetTimestamp();
        ToolTip.SetIsOpen(_owner, false);
        _owner.ClearValue(ToolTip.PlacementProperty);
        _owner.ClearValue(ToolTip.VerticalOffsetProperty);
        _owner = null;
    }
}
