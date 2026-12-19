using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using LostieLauncher.Content;

namespace LostieLauncher.Views.Dialogs;

public partial class SpecialVersionDialog : Window
{
    private string? _resultKey;

    public SpecialVersionDialog() => InitializeComponent();

    private SpecialVersionDialog(IStrings strings) : this()
    {
        TitleText.Text = strings.SpecialVersionDialogTitle;
        DescriptionText.Text = strings.SpecialVersionDialogDescription;
        KeyField.SetText(strings, strings.SpecialVersionDialogKeyLabel);
        ConfirmButton.Content = strings.BtnConfirm;
        CancelButton.Content = strings.BtnCancel;

        KeyboardShortcuts.RegisterDialog(
            this,
            onConfirm: ConfirmSwitch,
            onCancel: Close);
        KeyDialogCapture.Exclude(this);
        Closed += (_, _) => KeyField.Clear();
    }

    private void ConfirmSwitch()
    {
        if (!KeyField.TryGetKey(optional: false, out _resultKey)) return;

        Logs.DebugLogManager("Special version key confirmed.");
        Close();
    }

    public static string? Show(IStrings strings, Window? owner = null)
    {
        var dialog = new SpecialVersionDialog(strings);
        dialog.ShowAndWait(owner);

        return dialog._resultKey;
    }

    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.ClickCount == 1 && e.Properties.IsLeftButtonPressed) BeginMoveDrag(e);
    }

    private void CloseButton_Click(object? sender, RoutedEventArgs e) => Close();

    private void ConfirmButton_Click(object? sender, RoutedEventArgs e) => ConfirmSwitch();

    private void CancelButton_Click(object? sender, RoutedEventArgs e)
    {
        Logs.DebugLogManager("Special version dialog cancelled by user.");
        Close();
    }
}
