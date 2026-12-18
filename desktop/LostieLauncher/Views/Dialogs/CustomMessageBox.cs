using Avalonia.Controls;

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

public static class CustomMessageBox
{
    public static bool? Show(string title, string description, CustomMessageBoxButton button = CustomMessageBoxButton.OK, CustomMessageBoxIcon icon = CustomMessageBoxIcon.Update, Window? owner = null, CancellationToken cancellationToken = default)
    {
        Logs.InfoLogManager($"{nameof(CustomMessageBox)} is not migrated yet; returning false.");
        return false;
    }
}
