namespace LostieLauncher.Services;

public interface ITrayIconService : IDisposable
{
    public void Initialize(Action restore, Action exit);
}

internal sealed class EmptyTrayIconService : ITrayIconService
{
    public void Initialize(Action restore, Action exit)
    {
    }

    public void Dispose()
    {
    }
}
