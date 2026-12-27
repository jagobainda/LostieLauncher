using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace LostieLauncher.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly GlobalViewModel _globalViewModel;
    private readonly HomeViewModel _homeViewModel;
    private readonly GamesViewModel _gamesViewModel;
    private readonly LibraryViewModel _libraryViewModel;
    private readonly FaqsViewModel _faqsViewModel;
    private readonly SettingsViewModel _settingsViewModel;
    private bool _syncingOfflineFromLibrary;

    [ObservableProperty]
    public partial string CurrentTitle { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHomeActive))]
    [NotifyPropertyChangedFor(nameof(IsGamesActive))]
    [NotifyPropertyChangedFor(nameof(IsLibraryActive))]
    [NotifyPropertyChangedFor(nameof(IsFaqsActive))]
    [NotifyPropertyChangedFor(nameof(IsSettingsActive))]
    [NotifyPropertyChangedFor(nameof(IsRefreshVisible))]
    [NotifyCanExecuteChangedFor(nameof(RefreshDataCommand))]
    public partial ObservableObject CurrentViewModel { get; set; } = null!;

    public bool IsHomeActive => CurrentViewModel is HomeViewModel;
    public bool IsGamesActive => CurrentViewModel is GamesViewModel;
    public bool IsLibraryActive => CurrentViewModel is LibraryViewModel;
    public bool IsFaqsActive => CurrentViewModel is FaqsViewModel;
    public bool IsSettingsActive => CurrentViewModel is SettingsViewModel;
    public bool IsRefreshVisible => IsHomeActive || IsGamesActive || IsLibraryActive;
    public bool IsOfflineMode => _homeViewModel.IsOfflineMode;
    public bool IsTwitchLive => _homeViewModel.IsTwitchLive;

    public MainViewModel(GlobalViewModel globalViewModel, HomeViewModel homeViewModel, GamesViewModel gamesViewModel, LibraryViewModel libraryViewModel, FaqsViewModel faqsViewModel, SettingsViewModel settingsViewModel)
    {
        _globalViewModel = globalViewModel;
        _homeViewModel = homeViewModel;
        _gamesViewModel = gamesViewModel;
        _libraryViewModel = libraryViewModel;
        _faqsViewModel = faqsViewModel;
        _settingsViewModel = settingsViewModel;
        CurrentViewModel = _homeViewModel;

        _gamesViewModel.NavigateToLibraryRequested += () => CurrentViewModel = _libraryViewModel;

        _settingsViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SettingsViewModel.Strings)) UpdateCurrentTitle(CurrentViewModel);
            if (e.PropertyName == nameof(SettingsViewModel.DownloadDirectory)) OnDownloadDirectoryChanged();
        };

        _globalViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(GlobalViewModel.IsDownloading) or nameof(GlobalViewModel.IsRefreshing)) RefreshDataCommand.NotifyCanExecuteChanged();
        };

        _libraryViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LibraryViewModel.IsLoading)) RefreshDataCommand.NotifyCanExecuteChanged();
            if (e.PropertyName == nameof(LibraryViewModel.IsOfflineMode)) OnLibraryOfflineModeChanged();
        };

        _libraryViewModel.RetryCompleted += () => _ = _gamesViewModel.RefreshAsync();

        _gamesViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(GamesViewModel.IsLoading)) RefreshDataCommand.NotifyCanExecuteChanged();
        };

        _homeViewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(HomeViewModel.IsLoading)) RefreshDataCommand.NotifyCanExecuteChanged();
            if (e.PropertyName == nameof(HomeViewModel.IsOfflineMode)) OnOfflineModeChanged();
            if (e.PropertyName == nameof(HomeViewModel.IsTwitchLive)) OnPropertyChanged(nameof(IsTwitchLive));
        };

        _homeViewModel.BackgroundRefreshCompleted += OnHomeBackgroundRefreshCompleted;
        if (_homeViewModel.IsOfflineMode) _libraryViewModel.IsOfflineMode = true;
    }

    private void OnDownloadDirectoryChanged()
    {
        _ = _gamesViewModel.ReloadFromNewDirectoryAsync();
        _ = _libraryViewModel.RefreshAsync();
    }

    private void OnOfflineModeChanged()
    {
        _libraryViewModel.IsOfflineMode = _homeViewModel.IsOfflineMode;
        OnPropertyChanged(nameof(IsOfflineMode));
        if (IsOfflineMode || _globalViewModel.IsDownloading || _globalViewModel.IsRefreshing || _syncingOfflineFromLibrary) return;

        Logs.InfoLogManager("Maintenance flag cleared. Reloading the catalogue.");
        _ = ReloadCatalogueAsync();
    }

    private void OnLibraryOfflineModeChanged()
    {
        if (_homeViewModel.IsOfflineMode == _libraryViewModel.IsOfflineMode) return;

        _syncingOfflineFromLibrary = true;
        try
        {
            _homeViewModel.IsOfflineMode = _libraryViewModel.IsOfflineMode;
        }
        finally
        {
            _syncingOfflineFromLibrary = false;
        }
    }

    private void OnHomeBackgroundRefreshCompleted()
    {
        if (!_libraryViewModel.IsContentStale || _homeViewModel.IsOfflineMode || _globalViewModel.IsDownloading || _globalViewModel.IsRefreshing || _libraryViewModel.IsLoading)
            return;

        Logs.InfoLogManager("Retrying stale catalogue on periodic refresh.");
        _ = RetryStaleCatalogueAsync();
    }

    private async Task RetryStaleCatalogueAsync()
    {
        if (await _libraryViewModel.RefreshAsync(showLoading: false))
            await _gamesViewModel.RefreshAsync();
    }

    private async Task ReloadCatalogueAsync()
    {
        await _libraryViewModel.RefreshAsync();
        await _gamesViewModel.RefreshAsync();
    }

    partial void OnCurrentViewModelChanged(ObservableObject value) => UpdateCurrentTitle(value);

    private void UpdateCurrentTitle(ObservableObject viewModel) => CurrentTitle = viewModel switch
    {
        HomeViewModel => _settingsViewModel.Strings.TitleHome,
        GamesViewModel => _settingsViewModel.Strings.TitleGames,
        LibraryViewModel => _settingsViewModel.Strings.TitleLibrary,
        FaqsViewModel => _settingsViewModel.Strings.TitleFaqs,
        _ => _settingsViewModel.Strings.TitleSettings
    };

    [RelayCommand]
    private void NavigateToHome()
    {
        Logs.DebugLogManager("Navigating to Home.");
        CurrentViewModel = _homeViewModel;
    }

    [RelayCommand]
    private void NavigateToGames()
    {
        Logs.DebugLogManager("Navigating to Games.");
        CurrentViewModel = _gamesViewModel;
    }

    [RelayCommand]
    private void NavigateToLibrary()
    {
        Logs.DebugLogManager("Navigating to Library.");
        CurrentViewModel = _libraryViewModel;
    }

    [RelayCommand]
    private void NavigateToFaqs()
    {
        Logs.DebugLogManager("Navigating to FAQs.");
        CurrentViewModel = _faqsViewModel;
    }

    [RelayCommand]
    private void NavigateToSettings()
    {
        Logs.DebugLogManager("Navigating to Settings.");
        CurrentViewModel = _settingsViewModel;
    }

    [RelayCommand]
    private static void OpenSavedGames()
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games");

        if (Directory.Exists(path))
        {
            FolderLauncher.OpenFolder(path);
        }
        else
        {
            Logs.DebugLogManager($"Saved Games folder not found: {path}");
        }
    }

    [RelayCommand]
    private static void OpenGitHub() => UrlLauncher.OpenHttps("https://github.com/jagobainda/LostieLauncher");

    [RelayCommand]
    private static void OpenTwitch() => UrlLauncher.OpenHttps("https://www.twitch.tv/ericlostie");

    [RelayCommand]
    private static void OpenYouTube() => UrlLauncher.OpenHttps("https://www.youtube.com/@EricLostie");

    [RelayCommand]
    private static void OpenTwitter() => UrlLauncher.OpenHttps("https://x.com/Eric_Lostie");

    [RelayCommand(CanExecute = nameof(CanRefreshData))]
    private async Task RefreshDataAsync()
    {
        Logs.DebugLogManager("Data refresh started.");
        _globalViewModel.IsRefreshing = true;
        try
        {
            await Task.WhenAll(_homeViewModel.RefreshAsync(), _libraryViewModel.RefreshAsync());
            await _gamesViewModel.RefreshAsync();
            Logs.DebugLogManager("Data refresh completed.");
        }
        catch (Exception ex)
        {
            Logs.ErrorLogManager(ex);
        }
        finally
        {
            _globalViewModel.IsRefreshing = false;
        }
    }

    private bool CanRefreshData() => IsRefreshVisible &&
        !_globalViewModel.IsDownloading &&
        !_globalViewModel.IsRefreshing &&
        !_homeViewModel.IsLoading &&
        !_libraryViewModel.IsLoading &&
        !_gamesViewModel.IsLoading;
}

