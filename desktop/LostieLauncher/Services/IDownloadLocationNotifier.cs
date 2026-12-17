using LostieLauncher.Content;
using LostieLauncher.Models;
using LostieLauncher.ViewModels;
using LostieLauncher.Views.Dialogs;

namespace LostieLauncher.Services;

public interface IDownloadLocationNotifier
{
    public void NotifyDirectoryNotUsable(DirectoryProbeResult result);

    public bool ConfirmOneDriveDirectory(string directory);

    public void NotifyDownloadInProgress();
}

public sealed class WpfDownloadLocationNotifier(IUiDispatcher uiDispatcher) : IDownloadLocationNotifier
{
    public void NotifyDirectoryNotUsable(DirectoryProbeResult result) => uiDispatcher.Invoke(() =>
    {
        var strings = SettingsViewModel.Instance.Strings;
        var message = string.Format(strings.DownloadDirNotUsableMessage, result.Directory, DescribeStep(result.Outcome, strings));
        CustomMessageBox.Show(strings.DownloadDirNotUsableTitle, message, CustomMessageBoxButton.OK, CustomMessageBoxIcon.Error);
    });

    public bool ConfirmOneDriveDirectory(string directory) => uiDispatcher.Invoke(() =>
    {
        var strings = SettingsViewModel.Instance.Strings;
        var message = string.Format(strings.OneDriveWarningMessage, directory);
        return CustomMessageBox.Show(strings.OneDriveWarningTitle, message, CustomMessageBoxButton.YesNo, CustomMessageBoxIcon.Information) == true;
    });

    public void NotifyDownloadInProgress() => uiDispatcher.Invoke(() =>
    {
        var strings = SettingsViewModel.Instance.Strings;
        CustomMessageBox.Show(strings.UpdateCheckBusyTitle, strings.ChangeDownloadDirBusyMessage, CustomMessageBoxButton.OK, CustomMessageBoxIcon.Information);
    });

    private static string DescribeStep(DirectoryProbeOutcome outcome, IStrings strings) => outcome switch
    {
        DirectoryProbeOutcome.CannotCreate => strings.DownloadDirStepCreate,
        DirectoryProbeOutcome.CannotWrite => strings.DownloadDirStepWrite,
        _ => strings.DownloadDirStepRename,
    };
}
