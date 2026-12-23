using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.ViewModels;
using LostieLauncher.Views;
using Microsoft.Extensions.DependencyInjection;

namespace LostieLauncher.Core;

public static class DependencyInjection
{
    private const string ContentEndpoint = $"{Endpoints.CdnBaseUrl}/games/listado.json";
    private const string NotificationsEndpoint = $"{Endpoints.StaticCdnBaseUrl}/homepage-notifications.json";
    private const string FlagEndpoint = $"{Endpoints.StaticCdnBaseUrl}/flag.txt";
    private const string DownloadBaseUrl = $"{Endpoints.CdnBaseUrl}/games";
    private const string UpdateFeedUrl = $"{Endpoints.CdnBaseUrl}/public/installer/";
    private const string MinimumVersionUrl = $"{UpdateFeedUrl}minimum-version.json";
    private const string TwitchPreviewUrl = "https://static-cdn.jtvnw.net/previews-ttv/live_user_ericlostie-80x45.jpg";

    private static readonly AllowedHosts FirstPartyAllowedHosts = new(
    [
        Endpoints.CdnBaseUri.Host,
        new Uri(NotificationsEndpoint).Host
    ]);

    internal static readonly string UserAgent = $"LostieLauncher/{AppVersion.Packed ?? "unknown"}";

    public static IServiceProvider Configure()
    {
        var services = RegisterServices(new ServiceCollection());
        var provider = services.BuildServiceProvider();
        Logs.InfoLogManager("Dependency injection container built successfully.");
        return provider;
    }

    internal static IServiceCollection RegisterServices(IServiceCollection services)
    {
        services.AddSingleton(new ContentOptions(ContentEndpoint: ContentEndpoint, NotificationsEndpoint: NotificationsEndpoint, FlagEndpoint: FlagEndpoint));
        services.AddSingleton(new DownloadOptions(BaseUrl: DownloadBaseUrl));
        services.AddSingleton(new UpdateOptions(FeedUrl: UpdateFeedUrl, MinimumVersionUrl: MinimumVersionUrl));
        services.AddSingleton(new TwitchLiveOptions(PreviewUrl: TwitchPreviewUrl));
        services.AddSingleton(new InstalledGameManifestOptions(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LostieLauncher", "manifests")));

        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IWindowsStartupService, WindowsStartupService>();
        services.AddSingleton<IInstalledGameManifestStore, FileInstalledGameManifestStore>();
        services.AddSingleton<IContentService, ContentService>();
        services.AddSingleton<INetworkCostService, WindowsNetworkCostService>();
        services.AddSingleton<IDownloadService, DownloadService>();
        services.AddSingleton<IDownloadLocationService, DownloadLocationService>();
        services.AddSingleton<IDownloadLocationNotifier, DownloadLocationNotifier>();
        services.AddSingleton<IMessageDialog, MessageDialog>();
        services.AddSingleton<ILibraryDialogs, LibraryDialogs>();
        services.AddSingleton<IFolderPicker, FolderPicker>();
        services.AddSingleton<IUpdateGateway, VelopackUpdateGateway>();
        services.AddSingleton<IUpdateNotifier, UpdateNotifier>();
        services.AddSingleton<IMinimumVersionService, MinimumVersionService>();
        services.AddSingleton<ILauncherActivity>(provider => provider.GetRequiredService<GlobalViewModel>());
        services.AddSingleton<IUpdateService, UpdateService>();
        services.AddSingleton<ITwitchLiveService, TwitchLiveService>();
        services.AddSingleton<IUiDispatcher, AvaloniaUiDispatcher>();
        services.AddSingleton<IMainWindowState, AvaloniaMainWindowState>();
        services.AddSingleton<ITrayIconService, AvaloniaTrayIconService>();
        services.AddSingleton<IRemoteImageLoader, RemoteImageLoader>();
        services.AddHttpClient("Content", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false })
            .AddHttpMessageHandler(() => new AllowedHostRedirectHandler(FirstPartyAllowedHosts))
            .RemoveAllLoggers();
        services.AddHttpClient("SecurityFlag", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(3);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false })
            .AddHttpMessageHandler(() => new AllowedHostRedirectHandler(FirstPartyAllowedHosts))
            .RemoveAllLoggers();
        services.AddHttpClient("Download", client =>
        {
            client.Timeout = Timeout.InfiniteTimeSpan;
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { ConnectTimeout = TimeSpan.FromSeconds(20), AllowAutoRedirect = false })
            .AddHttpMessageHandler(() => new AllowedHostRedirectHandler(FirstPartyAllowedHosts))
            .RemoveAllLoggers();
        services.AddHttpClient("TwitchPreview", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(5);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false })
            .RemoveAllLoggers();

        services.AddSingleton<GlobalViewModel>();
        services.AddSingleton<HomeViewModel>();
        services.AddSingleton<GamesViewModel>();
        services.AddSingleton<LibraryViewModel>();
        services.AddSingleton<FaqsViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<MainViewModel>();

        services.AddSingleton<MainWindow>();

        return services;
    }
}
