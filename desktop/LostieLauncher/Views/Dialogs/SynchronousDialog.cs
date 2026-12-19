using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using Avalonia.Threading;
using System.Runtime.InteropServices;

namespace LostieLauncher.Views.Dialogs;

internal static class SynchronousDialog
{
    private const int HideWindowCommand = 0;

    private static Window? _openDialog;

    internal static void ShowAndWait(this Window dialog, Window? owner, CancellationToken cancellationToken = default)
    {
        var visibleOwner = FindVisibleOwner(owner);
        var previousDialog = _openDialog;
        nint? nextForegroundWindow = null;
        var ownerHandle = visibleOwner?.TryGetPlatformHandle()?.Handle ?? 0;
        bool? keepOwnerDisabled = null;
        var frame = new DispatcherFrame();
        using var registration = cancellationToken.Register(() => frame.Continue = false);

        _openDialog = dialog;
        try
        {
            if (visibleOwner is null)
            {
                if (ScreenUnderCursor(dialog) is { } screen)
                {
                    dialog.Position = screen.WorkingArea.Position;
                    dialog.LimitTo(screen);
                }

                dialog.Topmost = true;
                dialog.Closed += (_, _) => frame.Continue = false;
                dialog.Show();
                dialog.Activate();
            }
            else
            {
                if (dialog.Screens.ScreenFromWindow(visibleOwner) is { } screen) dialog.LimitTo(screen);

                if (GetActiveWindow() == 0 || visibleOwner.WindowState == WindowState.Minimized) dialog.Closing += (_, _) => nextForegroundWindow ??= HideAndGetForegroundWindow(dialog);

                if (!IsWindowEnabled(ownerHandle)) dialog.Closing += (_, _) => keepOwnerDisabled ??= !IsWindowEnabled(ownerHandle);

                dialog.ShowDialog(visibleOwner).ContinueWith(_ => frame.Continue = false, TaskContinuationOptions.ExecuteSynchronously);
            }

            Dispatcher.UIThread.PushFrame(frame);
        }
        finally
        {
            _openDialog = previousDialog;
            dialog.Close();
        }

        if (keepOwnerDisabled == true) EnableWindow(ownerHandle, false);
        if (nextForegroundWindow is { } window) SetForegroundWindow(window);
    }

    private static Window? FindVisibleOwner(Window? owner)
    {
        if (_openDialog is { IsVisible: true }) return _openDialog;

        var candidateOwner = owner ?? (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        return candidateOwner is { IsVisible: true } ? candidateOwner : null;
    }

    private static nint HideAndGetForegroundWindow(Window dialog)
    {
        if (dialog.TryGetPlatformHandle() is { } platformHandle) ShowWindow(platformHandle.Handle, HideWindowCommand);

        return GetForegroundWindow();
    }

    private static Screen? ScreenUnderCursor(Window dialog) =>
        (GetCursorPos(out var cursor) ? dialog.Screens.ScreenFromPoint(new PixelPoint(cursor.X, cursor.Y)) : null) ?? dialog.Screens.Primary;

    private static void LimitTo(this Window dialog, Screen screen)
    {
        dialog.MaxWidth = Math.Min(dialog.MaxWidth, screen.WorkingArea.Width / screen.Scaling);
        dialog.MaxHeight = Math.Min(dialog.MaxHeight, screen.WorkingArea.Height / screen.Scaling);
        dialog.MinWidth = Math.Min(dialog.MinWidth, dialog.MaxWidth);
        dialog.MinHeight = Math.Min(dialog.MinHeight, dialog.MaxHeight);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CursorPosition
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern bool GetCursorPos(out CursorPosition position);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern bool ShowWindow(nint window, int command);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern bool IsWindowEnabled(nint window);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern bool EnableWindow(nint window, bool enable);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint GetActiveWindow();

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern bool SetForegroundWindow(nint window);
}
