using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;

namespace LostieLauncher.Utils;

public static class Logs
{
    private static readonly Lock Sync = new();
    private static readonly string LogDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppDomain.CurrentDomain.FriendlyName, "logs");
    private static readonly string UserProfilePath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    private const string UserProfilePlaceholder = "%USERPROFILE%";

    private const string LogExtension = ".log";

    private const long MaxFileSizeBytes = 10L * 1024 * 1024;

    private const int RetentionMonths = 6;

    private static volatile bool _directoryEnsured;

    private static string? _activeMonth;
    private static int _activeIndex;
    private static long _activeSize;
    private static string? _activePath;

    private static readonly AsyncLocal<Action<string, string>?> TestSink = new();

    internal static IDisposable Capture(Action<string, string> sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        var previous = TestSink.Value;
        TestSink.Value = sink;
        return new CaptureScope(previous);
    }

    public static void ErrorLogManager(Exception e) => AddLog("ERROR", CreateLogLine("ERROR", FormatException(e)));

    public static void ErrorLogManager(string errorPersonalizado) => AddLog("ERROR", CreateLogString("ERROR", errorPersonalizado));

    [Conditional("DEBUG")]
    public static void DebugLogManager(string mensaje) => AddLog("DEBUG", CreateLogString("DEBUG", mensaje));

    public static void InfoLogManager(string mensaje) => AddLog("INFO", CreateLogString("INFO", mensaje));

    public static void NetworkFailureLogManager(Exception e, string operation, string outcome)
    {
        if (IsNetworkFailure(e))
            InfoLogManager($"{operation} failed ({e.GetType().Name}: {e.Message}); {outcome}.");
        else
            ErrorLogManager(e);
    }

    internal static bool IsNetworkFailure(Exception e) => e is HttpRequestException or OperationCanceledException;

    public static void PurgeOldLogs()
    {
        try
        {
            PurgeExpiredLogs(LogDirectory, DateTimeOffset.Now, RetentionMonths);
        }
        catch
        {
        }
    }

    private static string CreateLogString(string tipoLog, string mensajeLog) =>
        CreateLogLine(tipoLog, SanitizeMessage(mensajeLog));

    private static string CreateLogLine(string tipoLog, string formattedMessage)
    {
        var timestamp = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        var sb = new StringBuilder(64 + formattedMessage.Length);
        sb.Append(timestamp).Append(" [").Append(tipoLog).Append("] -> ").Append(formattedMessage);
        return sb.ToString();
    }

    internal static string SanitizeMessage(string message) =>
        RedactUserProfile(message, UserProfilePath)
            .Replace("\r", "\\r", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal)
            .Replace("\u0085", "\\u0085", StringComparison.Ordinal)
            .Replace("\u2028", "\\u2028", StringComparison.Ordinal)
            .Replace("\u2029", "\\u2029", StringComparison.Ordinal);

    internal static string FormatException(Exception e)
    {
        var normalized = RedactUserProfile(e.ToString(), UserProfilePath)
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Replace('\u0085', '\n')
            .Replace('\u2028', '\n')
            .Replace('\u2029', '\n');
        var lines = normalized.Split('\n');
        if (lines.Length <= 1) return lines[0];

        return string.Join(Environment.NewLine, lines.Select((line, index) => index == 0 ? line : "    " + line.TrimStart()));
    }

    internal static string RedactUserProfile(string text, string? userProfile)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrWhiteSpace(userProfile)) return text;

        var trimmed = userProfile.TrimEnd('\\', '/');
        if (trimmed.Length == 0) return text;

        var result = ReplacePathPrefix(text, trimmed);
        var forwardSlash = trimmed.Replace('\\', '/');
        return forwardSlash == trimmed ? result : ReplacePathPrefix(result, forwardSlash);
    }

    private static string ReplacePathPrefix(string text, string prefix)
    {
        var start = 0;
        StringBuilder? sb = null;

        while (start < text.Length)
        {
            var match = text.IndexOf(prefix, start, StringComparison.OrdinalIgnoreCase);
            if (match < 0) break;

            var matchEnd = match + prefix.Length;
            if (IsPathPrefixBoundary(text, match, matchEnd))
            {
                sb ??= new StringBuilder(text.Length);
                sb.Append(text, start, match - start);
                sb.Append(UserProfilePlaceholder);
                start = matchEnd;
            }
            else
            {
                sb?.Append(text, start, matchEnd - start);
                start = matchEnd;
            }
        }

        if (sb is null) return text;
        sb.Append(text, start, text.Length - start);
        return sb.ToString();
    }

    private static bool IsPathPrefixBoundary(string text, int matchStart, int matchEnd)
    {
        if (matchStart > 0 && char.IsLetterOrDigit(text[matchStart - 1])) return false;
        if (matchEnd >= text.Length) return true;

        var next = text[matchEnd];
        if (next == '.')
            return matchEnd + 1 >= text.Length || !char.IsLetterOrDigit(text[matchEnd + 1]);

        return next is '\\' or '/' or '\'' or '"' or ')' or ']' or '}' or ',' or ';' or ':' or ' ' or '\t' or '\r' or '\n';
    }

    private static void AddLog(string tipoLog, string nuevoLog)
    {
        var sink = TestSink.Value;
        if (sink is not null)
        {
            sink(tipoLog, nuevoLog);
            return;
        }

        try
        {
            var payload = nuevoLog + Environment.NewLine;

            lock (Sync)
            {
                EnsureDirectory();

                var month = DateTimeOffset.Now.ToString("yyyy-MM", CultureInfo.InvariantCulture);
                var path = ResolveActivePath(month);

                File.AppendAllText(path, payload, Encoding.UTF8);
                _activeSize += Encoding.UTF8.GetByteCount(payload);
            }
        }
        catch
        {
        }
    }

    private static string ResolveActivePath(string month)
    {
        (_activePath, _activeMonth, _activeIndex, _activeSize) =
            ResolveActiveFile(LogDirectory, month, MaxFileSizeBytes, _activePath, _activeMonth, _activeIndex, _activeSize);

        return _activePath;
    }

    internal static (string Path, string Month, int Index, long Size) ResolveActiveFile(
        string directory, string month, long maxBytes,
        string? activePath, string? activeMonth, int activeIndex, long activeSize)
    {
        if (activePath is null || activeMonth != month)
        {
            var (index, size) = ProbeMonth(directory, month, maxBytes);
            return (Path.Combine(directory, BuildLogFileName(month, index)), month, index, size);
        }

        if (activeSize >= maxBytes)
        {
            var rolled = activeIndex + 1;
            return (Path.Combine(directory, BuildLogFileName(month, rolled)), month, rolled, 0);
        }

        return (activePath, month, activeIndex, activeSize);
    }

    private static void EnsureDirectory()
    {
        if (_directoryEnsured) return;

        Directory.CreateDirectory(LogDirectory);
        _directoryEnsured = true;
    }

    internal static string BuildLogFileName(string month, int index) =>
        index <= 0 ? month + LogExtension : $"{month}.{index}{LogExtension}";

    internal static bool TryParseLogIndex(string fileName, string month, out int index)
    {
        index = 0;
        if (fileName.Equals(month + LogExtension, StringComparison.OrdinalIgnoreCase)) return true;

        var prefix = month + ".";
        if (!fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            || !fileName.EndsWith(LogExtension, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var middle = fileName[prefix.Length..^LogExtension.Length];
        return int.TryParse(middle, NumberStyles.None, CultureInfo.InvariantCulture, out index) && index > 0;
    }

    internal static (int Index, long Size) ProbeMonth(string directory, string month, long maxBytes)
    {
        var highest = -1;
        foreach (var path in EnumerateLogFiles(directory))
        {
            if (TryParseLogIndex(Path.GetFileName(path), month, out var idx) && idx > highest) highest = idx;
        }

        if (highest < 0) return (0, 0);

        var size = GetFileLength(Path.Combine(directory, BuildLogFileName(month, highest)));
        return size >= maxBytes ? (highest + 1, 0) : (highest, size);
    }

    internal static IReadOnlyList<string> SelectExpiredLogFiles(IEnumerable<string> fileNames, DateTimeOffset now, int retentionMonths)
    {
        var cutoff = new DateTime(now.Year, now.Month, 1).AddMonths(-retentionMonths);
        var expired = new List<string>();

        foreach (var fileName in fileNames)
        {
            if (TryParseMonth(fileName, out var month) && month < cutoff) expired.Add(fileName);
        }

        return expired;
    }

    internal static int PurgeExpiredLogs(string directory, DateTimeOffset now, int retentionMonths)
    {
        if (!Directory.Exists(directory)) return 0;

        var fileNames = EnumerateLogFiles(directory).Select(Path.GetFileName).OfType<string>();
        var removed = 0;

        foreach (var fileName in SelectExpiredLogFiles(fileNames, now, retentionMonths))
        {
            try
            {
                File.Delete(Path.Combine(directory, fileName));
                removed++;
            }
            catch (Exception ex)
            {
                ErrorLogManager(ex);
            }
        }

        return removed;
    }

    private static bool TryParseMonth(string fileName, out DateTime month)
    {
        var dot = fileName.IndexOf('.');
        var prefix = dot < 0 ? fileName : fileName[..dot];
        return DateTime.TryParseExact(prefix, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out month);
    }

    private static IEnumerable<string> EnumerateLogFiles(string directory) =>
        Directory.Exists(directory) ? Directory.EnumerateFiles(directory, "*" + LogExtension) : [];

    private static long GetFileLength(string path)
    {
        try
        {
            return new FileInfo(path).Length;
        }
        catch
        {
            return 0;
        }
    }

    private sealed class CaptureScope(Action<string, string>? previous) : IDisposable
    {
        public void Dispose() => TestSink.Value = previous;
    }
}
