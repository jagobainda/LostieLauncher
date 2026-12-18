namespace LostieLauncher.Services;

public interface IFolderPicker
{
    public string? PickFolder(string? initialDirectory);
}

internal sealed class WpfFolderPicker : IFolderPicker
{
    public string? PickFolder(string? initialDirectory)
    {
        Logs.InfoLogManager("Folder picker is not migrated yet; returning no folder.");
        return null;
    }
}
