using LostieLauncher.Content;
using LostieLauncher.Models;
using LostieLauncher.Views.Dialogs;

namespace LostieLauncher.Services;

public interface ILibraryDialogs
{
    public GameDownloadArgs? ConfirmDownload(GameInfo game, GameDownloadArgs args, string downloadPath, IStrings strings);
    public string? PromptSpecialVersionKey(IStrings strings);
}

internal sealed class WpfLibraryDialogs : ILibraryDialogs
{
    public GameDownloadArgs? ConfirmDownload(GameInfo game, GameDownloadArgs args, string downloadPath, IStrings strings) =>
        DownloadConfirmDialog.Show(game, args, downloadPath, strings);

    public string? PromptSpecialVersionKey(IStrings strings) => SpecialVersionDialog.Show(strings);
}
