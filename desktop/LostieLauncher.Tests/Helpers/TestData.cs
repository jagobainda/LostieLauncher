using LostieLauncher.Models;

namespace LostieLauncher.Tests.Helpers;

public static class TestData
{
    public static AppSettings AppSettings(
        AppLanguage language = AppLanguage.Esp,
        AppTheme theme = AppTheme.Volcarona,
        string? downloadDirectory = null) => new()
        {
            Language = language,
            Theme = theme,
            DownloadDirectory = downloadDirectory ?? Path.Combine(Path.GetTempPath(), "LostieLauncherTests-default"),
        };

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

    public static byte[] ZipWithSingleEntry(string entryName = "game.exe", string content = "v2.0")
    {
        using var buffer = new MemoryStream();
        using (var archive = new System.IO.Compression.ZipArchive(buffer, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true))
        using (var writer = new StreamWriter(archive.CreateEntry(entryName).Open()))
            writer.Write(content);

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
