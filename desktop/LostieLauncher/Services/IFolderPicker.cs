using Microsoft.Win32;

namespace LostieLauncher.Services;

public interface IFolderPicker
{
    public string? PickFolder(string? initialDirectory);
}

internal sealed class WpfFolderPicker : IFolderPicker
{
    public string? PickFolder(string? initialDirectory)
    {
        var dialog = new OpenFolderDialog();
        if (!string.IsNullOrEmpty(initialDirectory)) dialog.InitialDirectory = initialDirectory;
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }
}
