using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LostieLauncher.Content;
using LostieLauncher.Core;
using LostieLauncher.Models;
using LostieLauncher.Services;

namespace LostieLauncher.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private static SettingsViewModel? _instance;

    public static SettingsViewModel Instance => ResolveInstance(_instance);

    internal static SettingsViewModel ResolveInstance(SettingsViewModel? instance) => instance
        ?? throw new InvalidOperationException(
            $"{nameof(SettingsViewModel)}.{nameof(Instance)} was accessed before the DI container "
            + "constructed the singleton. Resolve SettingsViewModel (e.g. via MainViewModel) before "
            + "any static access, including XAML {x:Static} bindings.");

    [ObservableProperty]
    public partial AppLanguage Language { get; set; } = AppSettings.DefaultLanguage;

    [ObservableProperty]
    public partial IStrings Strings { get; set; } = GetStrings(AppSettings.DefaultLanguage);

    [ObservableProperty]
    public partial AppTheme Theme { get; set; } = AppSettings.DefaultTheme;

    [ObservableProperty]
    public partial bool StartWithWindows { get; set; }

    [ObservableProperty]
    public partial bool StartMinimized { get; set; }

    [ObservableProperty]
    public partial bool AutoUpdate { get; set; } = false;

    [ObservableProperty]
    public partial string DownloadDirectory { get; set; } = DownloadDefaults.DownloadDirectory;

    [ObservableProperty]
    public partial string GamesRootDirectory { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsDownloadDirectoryOneDriveSynced { get; set; }

    public static AppLanguage[] LanguageOptions { get; } = Enum.GetValues<AppLanguage>();
    public static AppTheme[] ThemeOptions { get; } = Enum.GetValues<AppTheme>();

    private ResourceInclude? _activeThemeDict;

    private readonly ISettingsService _settingsService;
    private readonly IWindowsStartupService _windowsStartupService;
    private readonly GlobalViewModel _globalViewModel;
    private readonly IUpdateService _updateService;
    private readonly IDownloadLocationService _downloadLocationService;
    private readonly IDownloadLocationNotifier _downloadLocationNotifier;
    private readonly IMessageDialog _messageDialog;
    private readonly IFolderPicker _folderPicker;
    private bool _hasSeenWelcome;
    private bool _isLoading;
    private bool _isCheckingForUpdates;

    public SettingsViewModel(ISettingsService settingsService, IWindowsStartupService windowsStartupService, GlobalViewModel globalViewModel,
        IUpdateService updateService, IDownloadLocationService downloadLocationService, IDownloadLocationNotifier downloadLocationNotifier,
        IMessageDialog messageDialog, IFolderPicker folderPicker)
    {
        ArgumentNullException.ThrowIfNull(messageDialog);
        ArgumentNullException.ThrowIfNull(folderPicker);

        _instance = this;
        _settingsService = settingsService;
        _windowsStartupService = windowsStartupService;
        _globalViewModel = globalViewModel;
        _updateService = updateService;
        _downloadLocationService = downloadLocationService;
        _downloadLocationNotifier = downloadLocationNotifier;
        _messageDialog = messageDialog;
        _folderPicker = folderPicker;
        _globalViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(GlobalViewModel.IsUninstalling)) BrowseDownloadDirectoryCommand.NotifyCanExecuteChanged();
        };

        try
        {
            _activeThemeDict = ApplicationResources.MergedDictionaries
                .OfType<ResourceInclude>()
                .FirstOrDefault(d => d.Source != null && d.Source.OriginalString.Contains("Themes/"));

            if (_activeThemeDict == null) ApplyTheme(Theme);

            LoadSettings();
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }
    }

    private void LoadSettings()
    {
        _isLoading = true;
        try
        {
            var settings = _settingsService.Load();
            Language = settings.Language;
            Theme = settings.Theme;
            StartWithWindows = _windowsStartupService.IsEnabled();
            StartMinimized = settings.StartMinimized;
            AutoUpdate = settings.AutoUpdate;
            DownloadDirectory = settings.DownloadDirectory;
            _hasSeenWelcome = settings.HasSeenWelcome;

            RefreshGamesRootState();
            Logs.DebugLogManager("Settings loaded.");
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void SaveSettings()
    {
        if (_isLoading) return;

        _settingsService.Save(new AppSettings
        {
            Language = Language,
            Theme = Theme,
            StartWithWindows = StartWithWindows,
            StartMinimized = StartMinimized,
            AutoUpdate = AutoUpdate,
            DownloadDirectory = DownloadDirectory,
            HasSeenWelcome = _hasSeenWelcome
        });
        Logs.DebugLogManager("Settings saved.");
    }

    partial void OnLanguageChanged(AppLanguage value)
    {
        Logs.DebugLogManager($"Language changed to: {value}.");
        Strings = GetStrings(value);
        SaveSettings();
    }

    private static IStrings GetStrings(AppLanguage language) =>
        (Enum.IsDefined(language) ? language : AppSettings.DefaultLanguage) switch
        {
            AppLanguage.Eng => new Eng(),
            AppLanguage.Cat => new Cat(),
            AppLanguage.Eus => new Eus(),
            AppLanguage.Gal => new Gal(),
            AppLanguage.Por => new Por(),
            AppLanguage.Val => new Val(),
            AppLanguage.Fra => new Fra(),
            _ => new Esp()
        };

    partial void OnThemeChanged(AppTheme value)
    {
        Logs.DebugLogManager($"Theme changed to: {value}.");
        ApplyTheme(value);
        SaveSettings();
    }

    partial void OnStartWithWindowsChanged(bool value)
    {
        if (!_isLoading)
        {
            var succeeded = value ? _windowsStartupService.Enable() : _windowsStartupService.Disable();
            if (!succeeded)
            {
                _isLoading = true;
                try
                {
                    StartWithWindows = _windowsStartupService.IsEnabled();
                }
                finally
                {
                    _isLoading = false;
                }
                return;
            }
        }
        Logs.InfoLogManager($"Start with Windows: {(value ? "enabled" : "disabled")}.");
        SaveSettings();
    }
    partial void OnStartMinimizedChanged(bool value)
    {
        Logs.InfoLogManager($"Start minimized: {(value ? "enabled" : "disabled")}.");
        SaveSettings();
    }
    partial void OnAutoUpdateChanged(bool value)
    {
        Logs.InfoLogManager($"Auto update: {(value ? "enabled" : "disabled")}.");
        SaveSettings();
    }
    partial void OnDownloadDirectoryChanged(string value)
    {
        Logs.InfoLogManager($"Download directory changed to: {value}.");
        SaveSettings();
        RefreshGamesRootState();
    }

    private void RefreshGamesRootState()
    {
        try
        {
            _settingsService.EnsureGamesRootDirectoryExists();
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }

        try
        {
            GamesRootDirectory = _settingsService.GetGamesRootDirectory();
            IsDownloadDirectoryOneDriveSynced = _downloadLocationService.IsOneDriveSynced(GamesRootDirectory);

            if (IsDownloadDirectoryOneDriveSynced)
                Logs.InfoLogManager($"The games root sits under a OneDrive-synced folder: {GamesRootDirectory}.");
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }
    }

    private void ApplyTheme(AppTheme theme)
    {
        if (TryApplyTheme(theme)) return;

        if (theme != AppSettings.DefaultTheme && TryApplyTheme(AppSettings.DefaultTheme))
            Logs.ErrorLogManager($"Theme '{theme}' could not be applied; reverted to default '{AppSettings.DefaultTheme}'.");
    }

    private bool TryApplyTheme(AppTheme theme)
    {
        try
        {
            var dicts = ApplicationResources.MergedDictionaries;

            var newThemeDict = new ResourceInclude((Uri?)null)
            {
                Source = new Uri($"avares://LostieLauncher/Themes/{theme}.axaml")
            };
            _ = newThemeDict.Loaded;

            if (_activeThemeDict != null) dicts.Remove(_activeThemeDict);

            dicts.Add(newThemeDict);
            _activeThemeDict = newThemeDict;
            Logs.DebugLogManager($"Theme applied: {theme}.");
            return true;
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
            return false;
        }
    }

    private static IResourceDictionary ApplicationResources =>
        Application.Current?.Resources ?? throw new InvalidOperationException("No Avalonia application is running.");

    public bool HasSeenWelcome => _hasSeenWelcome;
    public static string CurrentVersion => FormatVersion(AppVersion.Packed);

    internal static string FormatVersion(string? version) => version is null ? "Unknown" : "v" + version;

    public void MarkWelcomeSeen()
    {
        if (_hasSeenWelcome) return;

        _hasSeenWelcome = true;
        OnPropertyChanged(nameof(HasSeenWelcome));
        SaveSettings();
    }

    private bool CanBrowseDownloadDirectory() => !_globalViewModel.IsUninstalling;

    [RelayCommand(CanExecute = nameof(CanBrowseDownloadDirectory))]
    private void BrowseDownloadDirectory()
    {
        if (_globalViewModel.HasActiveOrPausedDownloads)
        {
            Logs.InfoLogManager("Download directory change blocked: a download is active or paused.");
            _downloadLocationNotifier.NotifyDownloadInProgress();
            return;
        }

        var result = _messageDialog.Confirm(Strings.ChangeDownloadDirTitle, Strings.ChangeDownloadDirMessage, MessageDialogIcon.Information);
        if (result != true) return;

        var directory = _folderPicker.PickFolder(DownloadDirectory);
        if (directory is null || !AcceptDownloadDirectory(directory)) return;

        Logs.InfoLogManager($"Download directory changed to: {directory}.");
        DownloadDirectory = directory;
    }

    private bool AcceptDownloadDirectory(string directory)
    {
        var probe = _downloadLocationService.Probe(directory);
        if (!probe.IsUsable)
        {
            Logs.ErrorLogManager($"Rejected download directory '{directory}': probe failed at {probe.Outcome} ({probe.Error}).");
            _downloadLocationNotifier.NotifyDirectoryNotUsable(probe);
            return false;
        }

        if (!_downloadLocationService.IsOneDriveSynced(directory)) return true;

        Logs.InfoLogManager($"Picked download directory '{directory}' is OneDrive-synced; asking the user to confirm.");
        if (_downloadLocationNotifier.ConfirmOneDriveDirectory(directory)) return true;

        Logs.InfoLogManager("The user declined the OneDrive-synced download directory.");
        return false;
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task CheckForUpdatesAsync()
    {
        if (_isCheckingForUpdates) return;

        Logs.InfoLogManager("Manual update check initiated.");

        if (_globalViewModel.IsDownloading)
        {
            Logs.InfoLogManager("Manual update check blocked: a download is in progress.");
            _updateService.NotifyDownloadInProgress();
            return;
        }

        _isCheckingForUpdates = true;
        try
        {
            await _updateService.CheckForUpdatesAsync(notifyWhenUpToDate: true);
        }
        finally
        {
            _isCheckingForUpdates = false;
        }
    }
}
