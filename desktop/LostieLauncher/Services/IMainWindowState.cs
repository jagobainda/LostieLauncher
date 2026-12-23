using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace LostieLauncher.Services;

public interface IMainWindowState
{
    public void Minimize();
    public void Restore();
}

internal sealed class AvaloniaMainWindowState : IMainWindowState
{
    public void Minimize()
    {
        if (MainWindow is { } mainWindow)
            mainWindow.WindowState = WindowState.Minimized;
    }

    public void Restore()
    {
        if (MainWindow is not { } mainWindow) return;

        mainWindow.WindowState = WindowState.Normal;
        mainWindow.Activate();
    }

    private static Window? MainWindow => (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
}
