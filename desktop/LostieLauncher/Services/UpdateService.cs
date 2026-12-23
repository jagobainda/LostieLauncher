namespace LostieLauncher.Services;

public interface IUpdateService
{
    public Task CheckForUpdatesAsync(bool notifyWhenUpToDate);

    public void NotifyDownloadInProgress();
}

public sealed class UpdateService : IUpdateService
{
    private readonly IUpdateGateway _gateway;
    private readonly IUpdateNotifier _notifier;
    private readonly IMinimumVersionService _minimumVersionService;
    private readonly ILauncherActivity _activity;
    private readonly SemaphoreSlim _checkGate = new(1, 1);

    public UpdateService(IUpdateGateway gateway, IUpdateNotifier notifier, IMinimumVersionService minimumVersionService, ILauncherActivity activity)
    {
        ArgumentNullException.ThrowIfNull(gateway);
        ArgumentNullException.ThrowIfNull(notifier);
        ArgumentNullException.ThrowIfNull(minimumVersionService);
        ArgumentNullException.ThrowIfNull(activity);
        _gateway = gateway;
        _notifier = notifier;
        _minimumVersionService = minimumVersionService;
        _activity = activity;
    }

    public async Task CheckForUpdatesAsync(bool notifyWhenUpToDate)
    {
        await _checkGate.WaitAsync().ConfigureAwait(false);
        try
        {
            Logs.InfoLogManager("Checking for updates...");

            var update = await _gateway.CheckForUpdatesAsync().ConfigureAwait(false);

            if (update is null)
            {
                Logs.InfoLogManager("No updates available.");
                if (notifyWhenUpToDate) _notifier.NotifyUpToDate();
                return;
            }

            Logs.InfoLogManager($"Update available: {update.Version}. Downloading...");

            await update.DownloadAsync().ConfigureAwait(false);

            if (await IsRequiredAsync(update).ConfigureAwait(false))
                await PromptRequiredAndApplyAsync(update).ConfigureAwait(false);
            else
                PromptAndApply(update);
        }
        catch (Exception ex)
        {
            Logs.NetworkFailureLogManager(ex, "Update check", "keeping the current version");
            if (notifyWhenUpToDate) _notifier.NotifyCheckFailed();
        }
        finally
        {
            _checkGate.Release();
        }
    }

    public void NotifyDownloadInProgress() => _notifier.NotifyDownloadInProgress();

    private async Task<bool> IsRequiredAsync(IUpdatePackage update)
    {
        var minimumVersion = await _minimumVersionService.GetMinimumVersionAsync().ConfigureAwait(false);
        var requirement = UpdateRequirementPolicy.Decide(update.Version, update.InstalledVersion, minimumVersion);

        if (requirement == UpdateRequirement.InvalidMinimum)
            Logs.ErrorLogManager($"Ignoring minimum launcher version '{minimumVersion}': it is invalid or newer than the offered {update.Version}.");

        return requirement == UpdateRequirement.Required;
    }

    private async Task PromptRequiredAndApplyAsync(IUpdatePackage update)
    {
        Logs.InfoLogManager($"Update to {update.Version} is required. Prompting once the main window is open and no download or game is active.");

        var accepted = await _activity.PromptWhileIdleAsync(cancellationToken => _notifier.PromptRequired(
            update.Version,
            () =>
            {
                if (!cancellationToken.IsCancellationRequested) Apply(update);
            },
            cancellationToken)).ConfigureAwait(false);

        if (!accepted) Logs.InfoLogManager($"Required update to {update.Version} was not accepted before closing.");
    }

    private void PromptAndApply(IUpdatePackage update)
    {
        if (_notifier.PromptApply(update.Version))
            Apply(update);
        else
            Logs.InfoLogManager($"Update to {update.Version} declined by user.");
    }

    private static void Apply(IUpdatePackage update)
    {
        Logs.InfoLogManager($"Applying update to {update.Version} and restarting.");
        update.ApplyAndRestart();
    }
}
