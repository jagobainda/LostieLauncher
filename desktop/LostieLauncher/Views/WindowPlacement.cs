using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;
using System.Runtime.InteropServices;

namespace LostieLauncher.Views;

internal static class WindowPlacement
{
    internal static void MoveToScreenUnderCursor(this Window window)
    {
        var screen = (GetCursorPos(out var cursor) ? window.Screens.ScreenFromPoint(new PixelPoint(cursor.X, cursor.Y)) : null) ?? window.Screens.Primary;
        if (screen is null) return;

        window.Position = screen.WorkingArea.Position;
        window.LimitTo(screen);
    }

    internal static void LimitTo(this Window window, Screen screen)
    {
        window.MaxWidth = Math.Min(window.MaxWidth, screen.WorkingArea.Width / screen.Scaling);
        window.MaxHeight = Math.Min(window.MaxHeight, screen.WorkingArea.Height / screen.Scaling);
        window.MinWidth = Math.Min(window.MinWidth, window.MaxWidth);
        window.MinHeight = Math.Min(window.MinHeight, window.MaxHeight);
    }

    internal static PixelSize ResizeWithin(this Window window, Screen screen, Size size)
    {
        var width = Math.Min(size.Width, screen.WorkingArea.Width / screen.Scaling);
        var height = Math.Min(size.Height, screen.WorkingArea.Height / screen.Scaling);

        (window.MinWidth, window.MaxWidth, window.Width) = (width, width, width);
        (window.MinHeight, window.MaxHeight, window.Height) = (height, height, height);
        return PixelSize.FromSize(new Size(width, height), screen.Scaling);
    }

    internal static void MoveInside(this Window window, PixelRect area, PixelSize size)
    {
        var position = new PixelPoint(
            Math.Clamp(window.Position.X, area.X, Math.Max(area.X, area.Right - size.Width)),
            Math.Clamp(window.Position.Y, area.Y, Math.Max(area.Y, area.Bottom - size.Height)));

        if (position != window.Position) window.Position = position;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CursorPosition
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern bool GetCursorPos(out CursorPosition position);
}
