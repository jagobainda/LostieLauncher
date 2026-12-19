using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using LostieLauncher.ViewModels;

namespace LostieLauncher.Views.Dialogs;

public partial class WelcomeDialog : Window
{
    public WelcomeDialog()
    {
        InitializeComponent();
        DataContext = SettingsViewModel.Instance;

        KeyboardShortcuts.RegisterDialog(
            this,
            onConfirm: Close,
            onCancel: Close);
    }

    public static new void Show(Window? owner = null) => new WelcomeDialog().ShowAndWait(owner);

    private void ContinueButton_Click(object? sender, RoutedEventArgs e) => Close();

    private void CloseButton_Click(object? sender, RoutedEventArgs e) => Close();

    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.ClickCount == 1 && e.Properties.IsLeftButtonPressed) BeginMoveDrag(e);
    }

    private void RepositoryButton_Click(object? sender, RoutedEventArgs e) => UrlLauncher.OpenHttps(SettingsViewModel.Instance.Strings.RepositoryUrl);
}
