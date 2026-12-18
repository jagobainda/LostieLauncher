using Avalonia;
using Avalonia.Threading;

namespace LostieLauncher.Services;

public interface IUiDispatcher
{
    public bool CheckAccess();
    public void Post(Action action);
    public bool TryInvoke(Action action);
    public void Invoke(Action action);
    public T Invoke<T>(Func<T> func);
}

internal sealed class AvaloniaUiDispatcher : IUiDispatcher
{
    public bool CheckAccess() => Application.Current is null || Dispatcher.UIThread.CheckAccess();

    public void Post(Action action)
    {
        if (Application.Current is not null) Dispatcher.UIThread.Post(action);
    }

    public bool TryInvoke(Action action)
    {
        if (Application.Current is null) return false;

        Dispatcher.UIThread.Invoke(action);
        return true;
    }

    public void Invoke(Action action)
    {
        if (!TryInvoke(action)) action();
    }

    public T Invoke<T>(Func<T> func) => Application.Current is null ? func() : Dispatcher.UIThread.Invoke(func);
}
