using LostieLauncher.ViewModels;
using System.ComponentModel;

namespace LostieLauncher.Services;

public interface ITrayIconService : IDisposable
{
    public void Initialize(Action restore, Action exit);
}

internal sealed class WinFormsTrayIconService(SettingsViewModel settings) : ITrayIconService
{
    private NotifyIcon? _notifyIcon;
    private ToolStripMenuItem? _openItem;
    private ToolStripMenuItem? _exitItem;

    public void Initialize(Action restore, Action exit)
    {
        _openItem = new ToolStripMenuItem();
        _exitItem = new ToolStripMenuItem();

        UpdateMenuText();

        _openItem.Click += (_, _) => restore();
        _exitItem.Click += (_, _) => exit();

        var contextMenu = new ContextMenuStrip();
        contextMenu.Items.Add(_openItem);
        contextMenu.Items.Add(new ToolStripSeparator());
        contextMenu.Items.Add(_exitItem);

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
            restore();
        };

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
        _openItem?.Text = strings.TrayOpen;
        _exitItem?.Text = strings.TrayExit;
        Logs.DebugLogManager("Tray menu text updated.");
    }

    public void Dispose()
    {
        settings.PropertyChanged -= OnSettingsPropertyChanged;
        _notifyIcon?.Dispose();
    }
}
