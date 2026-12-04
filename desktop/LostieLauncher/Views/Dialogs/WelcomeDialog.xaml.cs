using LostieLauncher.ViewModels;
using System.Windows;
using System.Windows.Input;

namespace LostieLauncher.Views.Dialogs;

public partial class WelcomeDialog : Window
{
    private WelcomeDialog()
    {
        InitializeComponent();
        DataContext = SettingsViewModel.Instance;

        KeyboardShortcuts.RegisterDialog(
            this,
            onConfirm: Close,
            onCancel: Close);
    }

    public static void Show(Window? owner = null)
    {
        var dialog = new WelcomeDialog();

        var candidateOwner = owner ?? Application.Current.MainWindow;
        if (candidateOwner?.IsLoaded == true) dialog.Owner = candidateOwner;

        dialog.ShowWithinWorkArea();
    }

    private void ContinueButton_Click(object sender, RoutedEventArgs e) => Close();

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) { if (e.ClickCount == 1) DragMove(); }

    private void RepositoryButton_Click(object sender, RoutedEventArgs e) => UrlLauncher.OpenHttps(SettingsViewModel.Instance.Strings.RepositoryUrl);
}
