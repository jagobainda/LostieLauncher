using LostieLauncher.Content;
using System.Windows;
using System.Windows.Input;

namespace LostieLauncher.Views.Dialogs;

public partial class SpecialVersionDialog : Window
{
    private string? _resultKey;

    private SpecialVersionDialog(IStrings strings)
    {
        InitializeComponent();

        TitleText.Text = strings.SpecialVersionDialogTitle;
        DescriptionText.Text = strings.SpecialVersionDialogDescription;
        KeyField.SetText(strings, strings.SpecialVersionDialogKeyLabel);
        ConfirmButton.Content = strings.BtnConfirm;
        CancelButton.Content = strings.BtnCancel;

        KeyboardShortcuts.RegisterDialog(
            this,
            onConfirm: ConfirmSwitch,
            onCancel: () => DialogResult = false);
        KeyDialogCapture.Exclude(this);
        Closed += (_, _) => KeyField.Clear();
    }

    private void ConfirmSwitch()
    {
        if (!KeyField.TryGetKey(optional: false, out _resultKey)) return;

        Logs.DebugLogManager("Special version key confirmed.");
        DialogResult = true;
    }

    public static string? Show(IStrings strings, Window? owner = null)
    {
        var dialog = new SpecialVersionDialog(strings);

        var candidateOwner = owner ?? Application.Current.MainWindow;
        if (candidateOwner?.IsLoaded == true) dialog.Owner = candidateOwner;

        return dialog.ShowWithinWorkArea() == true ? dialog._resultKey : null;
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 1) DragMove();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void ConfirmButton_Click(object sender, RoutedEventArgs e) => ConfirmSwitch();

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Logs.DebugLogManager("Special version dialog cancelled by user.");
        DialogResult = false;
    }
}
