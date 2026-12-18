using Avalonia.Controls;
using LostieLauncher.ViewModels;

namespace LostieLauncher.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        LimitToWorkArea();
    }

    public MainWindow(MainViewModel viewModel) : this()
    {
        DataContext = viewModel;
        Logs.DebugLogManager("MainWindow initialized.");
    }

    private void LimitToWorkArea()
    {
        if ((Screens.ScreenFromWindow(this) ?? Screens.Primary) is not { } screen) return;

        MaxWidth = screen.WorkingArea.Width / screen.Scaling;
        MaxHeight = screen.WorkingArea.Height / screen.Scaling;
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (e.CloseReason == WindowCloseReason.WindowClosing)
        {
            Logs.DebugLogManager("MainWindow closing — minimizing to tray.");
            e.Cancel = true;
            Hide();
        }

        base.OnClosing(e);
    }
}
