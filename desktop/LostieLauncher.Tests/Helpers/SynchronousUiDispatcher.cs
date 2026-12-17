using LostieLauncher.Services;

namespace LostieLauncher.Tests.Helpers;

public sealed class SynchronousUiDispatcher : IUiDispatcher
{
    public bool CheckAccess() => true;

    public void Post(Action action) => action();

    public bool TryInvoke(Action action)
    {
        action();
        return true;
    }

    public void Invoke(Action action) => action();

    public T Invoke<T>(Func<T> func) => func();
}
