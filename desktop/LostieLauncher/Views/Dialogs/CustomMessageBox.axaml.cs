using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace LostieLauncher.Views.Dialogs;

public enum CustomMessageBoxButton
{
    OK,
    YesNo
}

public enum CustomMessageBoxIcon
{
    Update,
    Information,
    Error
}

public partial class CustomMessageBox : Window
{
    private bool _result;

    public CustomMessageBox() => InitializeComponent();

    private CustomMessageBox(string title, string description, CustomMessageBoxButton button, CustomMessageBoxIcon icon, bool isDismissible) : this()
    {
        TitleText.Text = title;
        DescriptionText.Text = description;
        CloseButton.IsVisible = isDismissible;

        TitleIcon.Kind = icon switch
        {
            CustomMessageBoxIcon.Information => "Information",
            CustomMessageBoxIcon.Error => "Alert",
            _ => "Update",
        };

        if (button == CustomMessageBoxButton.YesNo)
        {
            OkPanel.IsVisible = false;
            YesNoPanel.IsVisible = true;

            KeyboardShortcuts.RegisterDialog(
                this,
                onConfirm: () => CloseWith(true),
                onCancel: () => CloseWith(false),
                onYes: () => CloseWith(true),
                onNo: () => CloseWith(false));
        }
        else
        {
            KeyboardShortcuts.RegisterDialog(
                this,
                onConfirm: () => CloseWith(true),
                onCancel: isDismissible ? Close : null);
        }
    }

    public static bool? Show(string title, string description, CustomMessageBoxButton button = CustomMessageBoxButton.OK, CustomMessageBoxIcon icon = CustomMessageBoxIcon.Update, Window? owner = null, bool isDismissible = true, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested) return false;

        var dialog = new CustomMessageBox(title, description, button, icon, isDismissible);
        var closedByOwner = false;
        if (!isDismissible) dialog.Closing += (_, e) =>
        {
            e.Cancel = e.CloseReason == WindowCloseReason.WindowClosing && !dialog._result && !cancellationToken.IsCancellationRequested;
            closedByOwner |= e.CloseReason == WindowCloseReason.OwnerWindowClosing;
        };

        dialog.ShowAndWait(owner, cancellationToken);
        return closedByOwner && !dialog._result ? Show(title, description, button, icon, owner, isDismissible, cancellationToken) : dialog._result;
    }

    private void CloseWith(bool result)
    {
        _result = result;
        Close();
    }

    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.ClickCount == 1 && e.Properties.IsLeftButtonPressed) BeginMoveDrag(e);
    }

    private void CloseButton_Click(object? sender, RoutedEventArgs e) => Close();

    private void OkButton_Click(object? sender, RoutedEventArgs e) => CloseWith(true);

    private void YesButton_Click(object? sender, RoutedEventArgs e) => CloseWith(true);

    private void NoButton_Click(object? sender, RoutedEventArgs e) => CloseWith(false);
}
