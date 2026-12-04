using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace LostieLauncher.Views.Dialogs;

internal static class DialogWorkArea
{
    internal static bool? ShowWithinWorkArea(this Window dialog)
    {
        var ownerHandle = new WindowInteropHelper(dialog).Owner;
        var screen = ownerHandle == IntPtr.Zero
            ? Screen.FromPoint(System.Windows.Forms.Cursor.Position)
            : Screen.FromHandle(ownerHandle);
        var area = screen.WorkingArea;
        var dpi = VisualTreeHelper.GetDpi(dialog);
        dialog.MaxWidth = Math.Min(dialog.MaxWidth, area.Width / dpi.DpiScaleX);
        dialog.MaxHeight = Math.Min(dialog.MaxHeight, area.Height / dpi.DpiScaleY);
        dialog.MinWidth = Math.Min(dialog.MinWidth, dialog.MaxWidth);
        dialog.MinHeight = Math.Min(dialog.MinHeight, dialog.MaxHeight);

        return dialog.ShowDialog();
    }
}
