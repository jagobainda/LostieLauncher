using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Threading;
using LostieLauncher.Controls;
using LostieLauncher.Core;
using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.ViewModels;
using LostieLauncher.Views;
using LostieLauncher.Views.Dialogs;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace LostieLauncher;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    private Mutex? _instanceMutex;
    private readonly EventWaitHandle? _showWindowEvent;
    private WaitHandleSignalListener? _showWindowListener;

    private const string FatalErrorTitle = "Lostie Launcher";
    private const string FatalErrorMessage = "A fatal error occurred and the launcher must close.\n\nThe details have been written to the log.";
    private const uint MessageBoxIconError = 0x10;

    private bool _startupCompleted;

    public App()
    {
    }

    internal App(Mutex instanceMutex, EventWaitHandle showWindowEvent)
    {
        _instanceMutex = instanceMutex;
        _showWindowEvent = showWindowEvent;
    }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            Dispatcher.UIThread.UnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += (_, ex) =>
            {
                if (ex.ExceptionObject is Exception e) Logs.ErrorLogManager(e);
            };
            TaskScheduler.UnobservedTaskException += (_, ex) =>
            {
                Logs.ErrorLogManager(ex.Exception);
                ex.SetObserved();
            };
            desktop.Exit += OnExit;

            Dispatcher.UIThread.Post(() => Start(desktop));
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void Start(IClassicDesktopStyleApplicationLifetime desktop)
    {
        if (_showWindowEvent is not null)
        {
            _showWindowListener = WaitHandleSignalListener.Start(_showWindowEvent, () => Dispatcher.UIThread.Post(RestoreMainWindow));
            Logs.DebugLogManager("Single-instance listener started.");
        }

        Resources.MergedDictionaries.Insert(0, new ResourceInclude((Uri?)null)
        {
            Source = new Uri($"avares://LostieLauncher/Themes/{AppSettings.DefaultTheme}.axaml")
        });

        Services = DependencyInjection.Configure();
        Resources[RemoteImage.LoaderResourceKey] = Services.GetRequiredService<IRemoteImageLoader>();

        Logs.PurgeOldLogs();
        Logs.InfoLogManager("Application started.");

        var updateService = Services.GetRequiredService<IUpdateService>();
        _ = Task.Run(() => updateService.CheckForUpdatesAsync(notifyWhenUpToDate: false));

        var mainViewModel = Services.GetRequiredService<MainViewModel>();

        Services.GetRequiredService<ITrayIconService>().Initialize(RestoreMainWindow, RequestShutdown);

        desktop.MainWindow = Services.GetRequiredService<MainWindow>();
        TrackMainWindowVisibility(desktop.MainWindow, Services.GetRequiredService<GlobalViewModel>());

        if (StartupWindowPolicy.ShouldShowOnStartup(SettingsViewModel.Instance.StartMinimized, SettingsViewModel.Instance.HasSeenWelcome))
        {
            var splash = new SplashWindow(() => ShowMainWindow(mainViewModel));
            splash.Closed += (_, _) => Dispatcher.UIThread.Post(CompleteStartup);
            splash.Show();
        }
        else
        {
            Logs.DebugLogManager("Window kept hidden on startup (StartMinimized).");
            CompleteStartup();
        }
    }

    internal static void TrackMainWindowVisibility(Window mainWindow, GlobalViewModel globalViewModel)
    {
        void Update() => globalViewModel.IsMainWindowVisible = mainWindow.IsLoaded && mainWindow.IsVisible;

        mainWindow.Loaded += (_, _) => Update();
        mainWindow.PropertyChanged += (_, e) =>
        {
            if (e.Property == Visual.IsVisibleProperty) Update();
        };
    }

    private static void ShowMainWindow(MainViewModel mainViewModel)
    {
        var mainWindow = Services.GetRequiredService<MainWindow>();

        if (!SettingsViewModel.Instance.HasSeenWelcome)
        {
            Logs.InfoLogManager("First launch detected — navigating to library and showing welcome dialog.");
            mainViewModel.NavigateToLibraryCommand.Execute(null);
        }

        mainWindow.Show();
    }

    private void CompleteStartup()
    {
        CompleteWelcomeIfNeeded(
            SettingsViewModel.Instance.HasSeenWelcome,
            () => WelcomeDialog.Show(Services.GetRequiredService<MainWindow>()),
            SettingsViewModel.Instance.MarkWelcomeSeen);

        _startupCompleted = true;
    }

    internal static void CompleteWelcomeIfNeeded(bool hasSeenWelcome, Action showWelcome, Action markWelcomeSeen)
    {
        if (hasSeenWelcome) return;

        showWelcome();
        markWelcomeSeen();
        Logs.InfoLogManager("Welcome dialog shown.");
    }

    private void OnDispatcherUnhandledException(object? sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Logs.ErrorLogManager(e.Exception);

        e.Handled = true;

        if (UnhandledExceptionPolicy.Decide(_startupCompleted) == UnhandledExceptionAction.Fatal) HandleFatalException();
    }

    private void HandleFatalException()
    {
        _ = MessageBoxW(GetActiveWindow(), FatalErrorMessage, FatalErrorTitle, MessageBoxIconError);

        Shutdown();
    }

    internal void RequestShutdown()
    {
        if (!ConfirmShutdown())
        {
            Logs.InfoLogManager("Shutdown cancelled by the user.");
            return;
        }

        Logs.InfoLogManager("Shutdown requested by the user.");
        Shutdown();
    }

    private static bool ConfirmShutdown()
    {
        var globalViewModel = Services?.GetService<GlobalViewModel>();
        if (globalViewModel is null) return true;

        var warning = ShutdownWarningPolicy.Decide(globalViewModel.IsDownloading, globalViewModel.IsGameRunning);
        if (warning == ShutdownWarning.None) return true;

        var strings = SettingsViewModel.Instance.Strings;
        var message = warning switch
        {
            ShutdownWarning.Both => strings.ExitWarningBothMessage,
            ShutdownWarning.Download => strings.ExitWarningDownloadMessage,
            ShutdownWarning.Game => strings.ExitWarningGameMessage,
            _ => throw new UnreachableException()
        };

        Logs.InfoLogManager($"Exit requested while busy ({warning}). Asking for confirmation.");
        return CustomMessageBox.Show(strings.ExitWarningTitle, message, CustomMessageBoxButton.YesNo, CustomMessageBoxIcon.Error) == true;
    }

    private void Shutdown() => (ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();

    private static void RestoreMainWindow()
    {
        Logs.DebugLogManager("Main window restored from tray.");
        var mainWindow = Services.GetRequiredService<MainWindow>();
        mainWindow.Show();
        mainWindow.WindowState = WindowState.Normal;
        mainWindow.Activate();
    }

    internal void ReleaseSingleInstanceLock()
    {
        Debug.Assert(Dispatcher.UIThread.CheckAccess(), "ReleaseSingleInstanceLock must run on the UI thread (mutex affinity).");

        if (_instanceMutex is null) return;

        try { _instanceMutex.ReleaseMutex(); } catch (Exception ex) { Logs.ErrorLogManager(ex); }
        _instanceMutex.Dispose();
        _instanceMutex = null;
        Logs.DebugLogManager("Single-instance lock released for restart.");
    }

    internal void ReacquireSingleInstanceLock()
    {
        Debug.Assert(Dispatcher.UIThread.CheckAccess(), "ReacquireSingleInstanceLock must run on the UI thread (mutex affinity).");

        _instanceMutex ??= new Mutex(true, Program.MutexName, out _);
        Logs.DebugLogManager("Single-instance lock re-acquired after a failed restart.");
    }

    private void OnExit(object? sender, ControlledApplicationLifetimeExitEventArgs e)
    {
        Logs.InfoLogManager("Application exiting.");
        _showWindowListener?.Dispose();
        _showWindowEvent?.Dispose();
        try { _instanceMutex?.ReleaseMutex(); } catch (Exception ex) { Logs.ErrorLogManager(ex); }
        _instanceMutex?.Dispose();
        try { (Services as IDisposable)?.Dispose(); } catch (Exception ex) { Logs.ErrorLogManager(ex); }
    }

    [DllImport("user32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern int MessageBoxW(nint owner, string text, string caption, uint type);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint GetActiveWindow();
}
