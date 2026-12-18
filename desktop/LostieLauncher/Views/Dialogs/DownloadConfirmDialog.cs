using Avalonia.Controls;
using LostieLauncher.Content;
using LostieLauncher.Models;

namespace LostieLauncher.Views.Dialogs;

public static class DownloadConfirmDialog
{
    public static GameDownloadArgs? Show(GameInfo game, GameDownloadArgs args, string downloadPath, IStrings strings, Window? owner = null)
    {
        Logs.InfoLogManager($"{nameof(DownloadConfirmDialog)} is not migrated yet; returning null.");
        return null;
    }
}
