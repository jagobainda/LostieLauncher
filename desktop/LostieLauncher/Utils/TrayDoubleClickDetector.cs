namespace LostieLauncher.Utils;

public sealed class TrayDoubleClickDetector(Func<long> clock, Func<uint> doubleClickTime)
{
    private long? _lastClick;

    public bool RegisterClick()
    {
        var now = clock();
        var isDoubleClick = now - _lastClick <= doubleClickTime();
        _lastClick = isDoubleClick ? null : now;
        return isDoubleClick;
    }
}
