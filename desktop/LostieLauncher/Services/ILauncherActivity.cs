namespace LostieLauncher.Services;

public interface ILauncherActivity
{
    public Task<bool> PromptWhileIdleAsync(Func<CancellationToken, bool> prompt);
}
