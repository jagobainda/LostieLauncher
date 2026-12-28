using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.ViewModels;
using System.IO.Compression;

namespace LostieLauncher.Tests.Helpers;

public static class TestData
{
    public const string SpecialVersionGuid = "11111111-2222-3333-4444-555555555555";

    public static AppSettings AppSettings(
        AppLanguage language = AppLanguage.Esp,
        AppTheme theme = AppTheme.Volcarona,
        string? downloadDirectory = null) => new()
        {
            Language = language,
            Theme = theme,
            DownloadDirectory = downloadDirectory ?? Path.Combine(Path.GetTempPath(), "LostieLauncherTests-default"),
        };

    public static SettingsViewModel SettingsViewModel(
        AppSettings? initial = null,
        ISettingsService? settingsService = null,
        GlobalViewModel? global = null,
        IWindowsStartupService? windowsStartupService = null,
        IUpdateService? updateService = null)
    {
        if (settingsService is null)
        {
            settingsService = Substitute.For<ISettingsService>();
            settingsService.Load().Returns(initial ?? new AppSettings());
        }

        return new(
            settingsService,
            windowsStartupService ?? Substitute.For<IWindowsStartupService>(),
            global ?? new GlobalViewModel(new SynchronousUiDispatcher()),
            updateService ?? Substitute.For<IUpdateService>(),
            Substitute.For<IDownloadLocationService>(),
            Substitute.For<IDownloadLocationNotifier>(),
            Substitute.For<IMessageDialog>(),
            Substitute.For<IFolderPicker>());
    }

    public static string SpecialVersionConfigText(
        string? overrideKey = null,
        string? overrideValue = null,
        string? omitKey = null)
    {
        var values = new Dictionary<string, string>
        {
            ["sha256"] = "abc",
            ["tipo"] = "beta",
            ["juego-principal"] = SpecialVersionGuid,
            ["vers"] = "1.2.3",
            ["archivo"] = "game.zip",
        };
        if (omitKey is not null) values.Remove(omitKey);
        if (overrideKey is not null) values[overrideKey] = overrideValue ?? string.Empty;
        return string.Join('\n', values.Select(kv => $"{kv.Key}={kv.Value}"));
    }

    public static GameInfo Game(
        string name = "Test Game",
        string version = "1.0.0",
        double pesoGB = 0.5,
        Guid? id = null,
        string sha256 = "",
        string logo = "") => new()
        {
            Id = id ?? Guid.NewGuid(),
            Nombre = name,
            Version = version,
            PesoGB = pesoGB,
            Url = "/games/test.zip",
            RutaRelativa = "test/test.exe",
            Sha256 = sha256,
            Logo = logo,
        };

    public static byte[] ZipWithSingleEntry(string entryName = "game.exe", string content = "v2.0") => Zip((entryName, content));

    public static byte[] Zip(params (string Name, string Content)[] entries)
    {
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                using var writer = new StreamWriter(archive.CreateEntry(name).Open());
                writer.Write(content);
            }
        }

        return buffer.ToArray();
    }

    public static LocalGameInfo LocalGame(
        string name = "Test Game",
        string version = "1.0.0",
        Guid? id = null,
        string? tipo = null) => new()
        {
            Id = id ?? Guid.NewGuid(),
            Nombre = name,
            Version = version,
            Tipo = tipo,
        };
}
