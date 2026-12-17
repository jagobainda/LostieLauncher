namespace LostieLauncher.Services;

public interface IUiDispatcher
{
    public bool CheckAccess();
    public void Post(Action action);
    public bool TryInvoke(Action action);
    public void Invoke(Action action);
    public T Invoke<T>(Func<T> func);
}

internal sealed class WpfUiDispatcher : IUiDispatcher
{
    public bool CheckAccess() => Application.Current?.Dispatcher.CheckAccess() ?? true;

    public void Post(Action action) => Application.Current?.Dispatcher.BeginInvoke(action);

    public bool TryInvoke(Action action)
    {
        var app = Application.Current;
        if (app is null) return false;

        app.Dispatcher.Invoke(action);
        return true;
    }

    public void Invoke(Action action)
    {
        if (!TryInvoke(action)) action();
    }

    public T Invoke<T>(Func<T> func)
    {
        var app = Application.Current;
        return app is null ? func() : app.Dispatcher.Invoke(func);
    }
}
