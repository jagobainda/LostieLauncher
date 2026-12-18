using Avalonia.Controls;
using LostieLauncher.Content;

namespace LostieLauncher.Views.Dialogs;

public static class SpecialVersionDialog
{
    public static string? Show(IStrings strings, Window? owner = null)
    {
        Logs.InfoLogManager($"{nameof(SpecialVersionDialog)} is not migrated yet; returning null.");
        return null;
    }
}
