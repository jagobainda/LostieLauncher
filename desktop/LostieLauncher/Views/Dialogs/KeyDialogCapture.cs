using Avalonia.Controls;
using System.Runtime.InteropServices;

namespace LostieLauncher.Views.Dialogs;

internal static class KeyDialogCapture
{
    private const uint ExcludeFromCapture = 0x11;

    internal static void Exclude(Window window)
    {
        var handle = window.TryGetPlatformHandle()?.Handle ?? 0;
        if (!SetWindowDisplayAffinity(handle, ExcludeFromCapture))
            Logs.ErrorLogManager($"Could not exclude the key dialog from capture (Win32 error {Marshal.GetLastPInvokeError()}).");
    }

    [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowDisplayAffinity(nint window, uint affinity);
}
