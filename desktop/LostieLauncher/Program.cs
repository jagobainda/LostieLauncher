using Avalonia;
using Avalonia.Controls;
using Velopack;

namespace LostieLauncher;

public static class Program
{
    internal const string MutexName = "LostieLauncherSingleInstance";
    private const string EventName = "LostieLauncherShowWindow";

    [STAThread]
    public static void Main(string[] args)
    {
        VelopackApp.Build().Run();

        var instanceMutex = new Mutex(true, MutexName, out var isNewInstance);
        if (!isNewInstance)
        {
            Logs.InfoLogManager("Another instance is already running. Signaling it and shutting down.");
            instanceMutex.Dispose();
            SignalRunningInstance();
            Logs.InfoLogManager("Application exiting.");
            return;
        }

        var showWindowEvent = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);

        BuildAvaloniaApp(() => new App(instanceMutex, showWindowEvent))
            .StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
    }

    private static AppBuilder BuildAvaloniaApp(Func<App> createApp) => AppBuilder.Configure(createApp).UsePlatformDetect();

    private static void SignalRunningInstance()
    {
        try
        {
            if (EventWaitHandle.TryOpenExisting(EventName, out var showEvent))
            {
                using (showEvent) showEvent.Set();
            }
            else
            {
                Logs.DebugLogManager("Could not open existing show-window event.");
            }
        }
        catch (Exception ex) { Logs.ErrorLogManager(ex); }
    }
}
