using LostieLauncher.Core;
using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.ViewModels;
using LostieLauncher.Views;
using LostieLauncher.Views.Dialogs;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Velopack;

namespace LostieLauncher;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    private Mutex? _instanceMutex;
    private EventWaitHandle? _showWindowEvent;
    private WaitHandleSignalListener? _showWindowListener;

    private const string MutexName = "LostieLauncherSingleInstance";
    private const string EventName = "LostieLauncherShowWindow";

    private const string FatalErrorTitle = "Lostie Launcher";
    private const string FatalErrorMessage = "A fatal error occurred and the launcher must close.\n\nThe details have been written to the log.";

    private bool _startupCompleted;

    private NotifyIcon? _notifyIcon;
    private ToolStripMenuItem? _trayOpenItem;
    private ToolStripMenuItem? _trayExitItem;

    protected override void OnStartup(StartupEventArgs e)
    {
        VelopackApp.Build().Run();

        _instanceMutex = new Mutex(true, MutexName, out var isNewInstance);
        if (!isNewInstance)
        {
            Logs.InfoLogManager("Another instance is already running. Signaling it and shutting down.");
            _instanceMutex.Dispose();
            _instanceMutex = null;
            SignalRunningInstance();
            Shutdown();
            return;
        }

        _showWindowEvent = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);
        _showWindowListener = WaitHandleSignalListener.Start(_showWindowEvent, () => Dispatcher.BeginInvoke(RestoreMainWindow));
        Logs.DebugLogManager("Single-instance listener started.");

        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, ex) =>
        {
            if (ex.ExceptionObject is Exception e) Logs.ErrorLogManager(e);
        };
        TaskScheduler.UnobservedTaskException += (_, ex) =>
        {
            Logs.ErrorLogManager(ex.Exception);
            ex.SetObserved();
        };

        Resources.MergedDictionaries.Insert(0, new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/Themes/{AppSettings.DefaultTheme}.xaml")
        });

        Services = DependencyInjection.Configure();

        Logs.PurgeOldLogs();
        Logs.InfoLogManager("Application started.");

        var updateService = Services.GetRequiredService<IUpdateService>();
        _ = Task.Run(() => updateService.CheckForUpdatesAsync(notifyWhenUpToDate: false));

        var mainViewModel = Services.GetRequiredService<MainViewModel>();

        InitializeTrayIcon();

        MainWindow = Services.GetRequiredService<MainWindow>();
        TrackMainWindowVisibility(MainWindow, Services.GetRequiredService<GlobalViewModel>());

        if (StartupWindowPolicy.ShouldShowOnStartup(SettingsViewModel.Instance.StartMinimized, SettingsViewModel.Instance.HasSeenWelcome))
        {
            var splash = new SplashWindow(() => ShowMainWindow(mainViewModel));
            splash.Closed += (_, _) => CompleteStartup();
            splash.Show();
        }
        else
        {
            Logs.DebugLogManager("Window kept hidden on startup (StartMinimized).");
            CompleteStartup();
        }

        base.OnStartup(e);
    }

    private static void TrackMainWindowVisibility(Window mainWindow, GlobalViewModel globalViewModel)
    {
        void Update() => globalViewModel.IsMainWindowVisible = mainWindow.IsLoaded && mainWindow.IsVisible;

        mainWindow.Loaded += (_, _) => Update();
        mainWindow.IsVisibleChanged += (_, _) => Update();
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

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Logs.ErrorLogManager(e.Exception);

        e.Handled = true;

        if (UnhandledExceptionPolicy.Decide(_startupCompleted) == UnhandledExceptionAction.Fatal) HandleFatalException();
    }

    private void HandleFatalException()
    {
        try
        {
            System.Windows.MessageBox.Show(FatalErrorMessage, FatalErrorTitle, MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (Exception ex) { Logs.ErrorLogManager(ex); }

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

    private void InitializeTrayIcon()
    {
        _trayOpenItem = new ToolStripMenuItem();
        _trayExitItem = new ToolStripMenuItem();

        UpdateTrayMenuText();

        _trayOpenItem.Click += (_, _) => RestoreMainWindow();
        _trayExitItem.Click += (_, _) => RequestShutdown();

        var contextMenu = new ContextMenuStrip();
        contextMenu.Items.Add(_trayOpenItem);
        contextMenu.Items.Add(new ToolStripSeparator());
        contextMenu.Items.Add(_trayExitItem);

        Icon? icon = null;
        try { icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!); } catch (Exception ex) { Logs.ErrorLogManager(ex); }

        _notifyIcon = new NotifyIcon
        {
            Icon = icon ?? SystemIcons.Application,
            Text = "Lostie Launcher",
            ContextMenuStrip = contextMenu,
            Visible = true
        };

        _notifyIcon.DoubleClick += (_, _) =>
        {
            Logs.DebugLogManager("Tray icon double-clicked.");
            RestoreMainWindow();
        };

        Logs.DebugLogManager("Tray icon initialized.");

        SettingsViewModel.Instance.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SettingsViewModel.Strings)) UpdateTrayMenuText();
        };
    }

    private void UpdateTrayMenuText()
    {
        var strings = SettingsViewModel.Instance.Strings;
        _trayOpenItem?.Text = strings.TrayOpen;
        _trayExitItem?.Text = strings.TrayExit;
        Logs.DebugLogManager("Tray menu text updated.");
    }

    private static void RestoreMainWindow()
    {
        Logs.DebugLogManager("Main window restored from tray.");
        var mainWindow = Services.GetRequiredService<MainWindow>();
        mainWindow.Show();
        mainWindow.WindowState = WindowState.Normal;
        mainWindow.Activate();
    }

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

    internal void ReleaseSingleInstanceLock()
    {
        Debug.Assert(CheckAccess(), "ReleaseSingleInstanceLock must run on the UI thread (mutex affinity).");

        if (_instanceMutex is null) return;

        try { _instanceMutex.ReleaseMutex(); } catch (Exception ex) { Logs.ErrorLogManager(ex); }
        _instanceMutex.Dispose();
        _instanceMutex = null;
        Logs.DebugLogManager("Single-instance lock released for restart.");
    }

    internal void ReacquireSingleInstanceLock()
    {
        Debug.Assert(CheckAccess(), "ReacquireSingleInstanceLock must run on the UI thread (mutex affinity).");

        _instanceMutex ??= new Mutex(true, MutexName, out _);
        Logs.DebugLogManager("Single-instance lock re-acquired after a failed restart.");
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Logs.InfoLogManager("Application exiting.");
        _showWindowListener?.Dispose();
        _showWindowEvent?.Dispose();
        try { _instanceMutex?.ReleaseMutex(); } catch (Exception ex) { Logs.ErrorLogManager(ex); }
        _instanceMutex?.Dispose();
        try { _notifyIcon?.Dispose(); } catch (Exception ex) { Logs.ErrorLogManager(ex); }
        try { (Services as IDisposable)?.Dispose(); } catch (Exception ex) { Logs.ErrorLogManager(ex); }
        base.OnExit(e);
    }
}

