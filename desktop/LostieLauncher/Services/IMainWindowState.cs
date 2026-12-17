using System.Windows;

namespace LostieLauncher.Services;

public interface IMainWindowState
{
    public void Minimize();
    public void Restore();
}

internal sealed class WpfMainWindowState : IMainWindowState
{
    public void Minimize()
    {
        if (Application.Current?.MainWindow is { } mainWindow)
            mainWindow.WindowState = WindowState.Minimized;
    }

    public void Restore()
    {
        if (Application.Current?.MainWindow is not { } mainWindow) return;

        mainWindow.WindowState = WindowState.Normal;
        mainWindow.Activate();
    }
}
