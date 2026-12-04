namespace LostieLauncher.Models;

public class AppSettings
{
    internal const AppLanguage DefaultLanguage = AppLanguage.Esp;
    internal const AppTheme DefaultTheme = AppTheme.Volcarona;

    public AppLanguage Language { get; set; } = DefaultLanguage;
    public AppTheme Theme { get; set; } = DefaultTheme;
    public bool StartWithWindows { get; set; }
    public bool StartMinimized { get; set; }
    public bool AutoUpdate { get; set; } = false;
    public string DownloadDirectory { get; set; } = DownloadDefaults.DownloadDirectory;
    public bool HasSeenWelcome { get; set; } = false;
}
