using Avalonia.Controls;
using System.Runtime.InteropServices;

namespace LostieLauncher.Views;

internal static class SystemMenu
{
    private const uint SystemMenuStyle = 0x00080000;
    private const uint SystemKeyDownMessage = 0x0104;
    private const uint SystemKeyUpMessage = 0x0105;
    private const uint SystemCommandMessage = 0x0112;
    private const nint SpaceKey = 0x20;
    private const nint KeyMenuCommand = 0xF100;
    private const nint CommandMask = 0xFFF0;

    internal static void EnableSystemMenu(this Window window)
    {
        Win32Properties.AddWindowStylesCallback(window, (style, extendedStyle) => (style | SystemMenuStyle, extendedStyle));
        Win32Properties.AddWndProcHookCallback(window, LeaveMenuKeysToWindows);
    }

    private static nint LeaveMenuKeysToWindows(nint window, uint message, nint wParam, nint lParam, ref bool handled)
    {
        if (message is SystemKeyDownMessage or SystemKeyUpMessage && wParam == SpaceKey)
        {
            handled = true;
            return 0;
        }

        if (message != SystemCommandMessage || (wParam & CommandMask) != KeyMenuCommand || lParam != 0) return 0;

        handled = true;
        return DefWindowProcW(window, message, wParam, lParam);
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint DefWindowProcW(nint window, uint message, nint wParam, nint lParam);
}
