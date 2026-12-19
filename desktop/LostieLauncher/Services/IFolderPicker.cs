using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace LostieLauncher.Services;

public interface IFolderPicker
{
    public string? PickFolder(string? initialDirectory);
}

internal sealed class FolderPicker : IFolderPicker
{
    public string? PickFolder(string? initialDirectory)
    {
        if ((Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow is not { } mainWindow) return null;

        var frame = new DispatcherFrame();
        var picking = PickFolderAsync(mainWindow.StorageProvider, initialDirectory);
        picking.ContinueWith(_ => frame.Continue = false, TaskContinuationOptions.ExecuteSynchronously);
        Dispatcher.UIThread.PushFrame(frame);

        return picking.IsCompleted ? picking.GetAwaiter().GetResult() : null;
    }

    internal static async Task<string?> PickFolderAsync(IStorageProvider storageProvider, string? initialDirectory)
    {
        var options = new FolderPickerOpenOptions();
        if (!string.IsNullOrEmpty(initialDirectory)) options.SuggestedStartLocation = await storageProvider.TryGetFolderFromPathAsync(initialDirectory);

        var folders = await storageProvider.OpenFolderPickerAsync(options).ConfigureAwait(false);
        return folders is [var folder] ? folder.TryGetLocalPath() : null;
    }
}
