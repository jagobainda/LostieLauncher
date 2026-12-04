using LostieLauncher.Views.Dialogs;

namespace LostieLauncher.Services;

public enum MessageDialogIcon
{
    Information,
    Error
}

public interface IMessageDialog
{
    public void Show(string title, string message, MessageDialogIcon icon);
    public bool? Confirm(string title, string message, MessageDialogIcon icon, CancellationToken cancellationToken = default);
}

internal sealed class WpfMessageDialog : IMessageDialog
{
    public void Show(string title, string message, MessageDialogIcon icon) =>
        CustomMessageBox.Show(title, message, CustomMessageBoxButton.OK, ToWpfIcon(icon));

    public bool? Confirm(string title, string message, MessageDialogIcon icon, CancellationToken cancellationToken = default) =>
        CustomMessageBox.Show(title, message, CustomMessageBoxButton.YesNo, ToWpfIcon(icon), cancellationToken: cancellationToken);

    private static CustomMessageBoxIcon ToWpfIcon(MessageDialogIcon icon) =>
        icon == MessageDialogIcon.Error ? CustomMessageBoxIcon.Error : CustomMessageBoxIcon.Information;
}
