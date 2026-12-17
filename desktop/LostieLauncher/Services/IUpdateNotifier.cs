using LostieLauncher.ViewModels;
using LostieLauncher.Views.Dialogs;

namespace LostieLauncher.Services;

public interface IUpdateNotifier
{
    public void NotifyUpToDate();
    public void NotifyCheckFailed();
    public void NotifyDownloadInProgress();

    public bool PromptApply(string version);
}

public sealed class WpfUpdateNotifier(IUiDispatcher uiDispatcher) : IUpdateNotifier
{
    public void NotifyUpToDate() => uiDispatcher.Invoke(() =>
    {
        var strings = SettingsViewModel.Instance.Strings;
        CustomMessageBox.Show(strings.UpToDateTitle, strings.UpToDateMessage, CustomMessageBoxButton.OK, CustomMessageBoxIcon.Information);
    });

    public void NotifyCheckFailed() => uiDispatcher.Invoke(() =>
    {
        var strings = SettingsViewModel.Instance.Strings;
        CustomMessageBox.Show(strings.UpdateCheckFailedTitle, strings.UpdateCheckFailedMessage, CustomMessageBoxButton.OK, CustomMessageBoxIcon.Error);
    });

    public void NotifyDownloadInProgress() => uiDispatcher.Invoke(() =>
    {
        var strings = SettingsViewModel.Instance.Strings;
        CustomMessageBox.Show(strings.UpdateCheckBusyTitle, strings.UpdateCheckBusyMessage, CustomMessageBoxButton.OK, CustomMessageBoxIcon.Information);
    });

    public bool PromptApply(string version) => uiDispatcher.Invoke(() =>
    {
        var strings = SettingsViewModel.Instance.Strings;
        var result = CustomMessageBox.Show(strings.UpdateAvailableTitle, string.Format(strings.UpdateAvailableMessage, version), CustomMessageBoxButton.YesNo, CustomMessageBoxIcon.Update);
        return result == true;
    });
}
