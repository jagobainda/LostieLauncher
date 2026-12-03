using System.IO;

namespace LostieLauncher.Utils;

public static class AtomicFileWriter
{
    public static async Task WriteAllTextAsync(string path, string content, CancellationToken ct = default)
    {
        var tempPath = path + ".tmp";
        try
        {
            await File.WriteAllTextAsync(tempPath, content, ct).ConfigureAwait(false);
            File.Move(tempPath, path, overwrite: true);
        }
        catch
        {
            try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
            throw;
        }
    }
}
