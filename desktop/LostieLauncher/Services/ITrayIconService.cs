using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;
using LostieLauncher.ViewModels;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace LostieLauncher.Services;

public interface ITrayIconService : IDisposable
{
    public void Initialize(Action restore, Action exit);
}

internal sealed class AvaloniaTrayIconService(SettingsViewModel settings) : ITrayIconService
{
    private static readonly Uri IconUri = new("avares://LostieLauncher/Assets/app.ico");

    private readonly TrayDoubleClickDetector _clicks = new(() => Environment.TickCount64, GetDoubleClickTime);
    private TrayIcon? _trayIcon;
    private NativeMenuItem? _openItem;
    private NativeMenuItem? _exitItem;

    public void Initialize(Action restore, Action exit)
    {
        _openItem = new NativeMenuItem();
        _exitItem = new NativeMenuItem();

        UpdateMenuText();

        _openItem.Click += (_, _) => restore();
        _exitItem.Click += (_, _) => exit();

        using var icon = AssetLoader.Open(IconUri);
        _trayIcon = new TrayIcon
        {
            Icon = new WindowIcon(icon),
            ToolTipText = "Lostie Launcher",
            Menu = [_openItem, new NativeMenuItemSeparator(), _exitItem]
        };

        _trayIcon.Clicked += (_, _) =>
        {
            if (!_clicks.RegisterClick()) return;

            Logs.DebugLogManager("Tray icon double-clicked.");
            restore();
        };

        TrayIcon.SetIcons(Application.Current!, [_trayIcon]);

        Logs.DebugLogManager("Tray icon initialized.");

        settings.PropertyChanged += OnSettingsPropertyChanged;
    }

    private void OnSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.Strings)) UpdateMenuText();
    }

    private void UpdateMenuText()
    {
        var strings = settings.Strings;
        _openItem?.Header = strings.TrayOpen;
        _exitItem?.Header = strings.TrayExit;
        Logs.DebugLogManager("Tray menu text updated.");
    }

    public void Dispose()
    {
        settings.PropertyChanged -= OnSettingsPropertyChanged;
        _trayIcon?.Dispose();
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern uint GetDoubleClickTime();
}
