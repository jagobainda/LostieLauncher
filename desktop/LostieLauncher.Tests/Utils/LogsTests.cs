using LostieLauncher.Utils;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace LostieLauncher.Tests.Utils;

public class LogsTests
{
    private static string InvokeCreateLogString(string tipo, string mensaje)
    {
        var method = typeof(Logs).GetMethod("CreateLogString", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("CreateLogString not found.");
        return (string)method.Invoke(null, [tipo, mensaje])!;
    }

    [Theory]
    [InlineData("ERROR")]
    [InlineData("DEBUG")]
    [InlineData("INFO")]
    public void CreateLogString_WithKnownLevel_EmitsBracketedLevelAndArrowSeparator(string level)
    {
        var line = InvokeCreateLogString(level, "msg");

        line.ShouldContain($"[{level}] -> msg");
    }

    [Fact]
    public void CreateLogString_WithMessage_PreservesMessageVerbatim()
    {
        const string message = "Something happened with id=42 and path=C:\\foo\\bar.txt";

        var line = InvokeCreateLogString("INFO", message);

        line.ShouldEndWith(message);
    }

    [Fact]
    public void CreateLogString_TimestampPrefix_FollowsInvariantSortableFormat()
    {
        var line = InvokeCreateLogString("DEBUG", "x");
        var prefix = line[..19];

        var parsed = DateTime.TryParseExact(
            prefix, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
        parsed.ShouldBeTrue($"Timestamp prefix '{prefix}' is not in 'yyyy-MM-dd HH:mm:ss' format.");
    }

    [Fact]
    public void CreateLogString_WithEmptyMessage_StillEmitsLevelAndArrow()
    {
        var line = InvokeCreateLogString("ERROR", string.Empty);

        line.ShouldEndWith("[ERROR] -> ");
    }

    [Fact]
    public void CreateLogString_TimestampAndLevel_AreSeparatedBySingleSpace()
    {
        var line = InvokeCreateLogString("INFO", "hello");

        line[19].ShouldBe(' ');
        line[20].ShouldBe('[');
    }

    [Theory]
    [InlineData(typeof(HttpRequestException), true)]
    [InlineData(typeof(TaskCanceledException), true)]
    [InlineData(typeof(OperationCanceledException), true)]
    [InlineData(typeof(JsonException), false)]
    [InlineData(typeof(InvalidOperationException), false)]
    public void IsNetworkFailure_ClassifiesOnlyTransportFailuresAndTimeoutsAsNetworkFailures(Type exceptionType, bool expected)
    {
        var exception = (Exception)Activator.CreateInstance(exceptionType)!;

        var isNetworkFailure = Logs.IsNetworkFailure(exception);

        isNetworkFailure.ShouldBe(expected);
    }

    [Fact]
    public void DebugLogManager_HasConditionalDebugAttribute_SoReleaseOmitsDebugLogs()
    {
        var method = typeof(Logs).GetMethod(nameof(Logs.DebugLogManager), BindingFlags.Static | BindingFlags.Public);

        method.ShouldNotBeNull();
        method.GetCustomAttributes<ConditionalAttribute>()
            .Select(a => a.ConditionString)
            .ShouldContain("DEBUG");
    }

    [Theory]
    [InlineData("Game\n2026-11-30 12:00:00 [INFO] -> Forged")]
    [InlineData("Game\r\n2026-11-30 12:00:00 [ERROR] -> Forged")]
    [InlineData("Game\rForged")]
    [InlineData("Game\u0085Forged")]
    [InlineData("Game\u2028Forged")]
    [InlineData("Game\u2029Forged")]
    public void CreateLogString_WithLineBreaks_EscapesLineBreaksToPreventLogForging(string message)
    {
        var line = InvokeCreateLogString("INFO", message);

        line.ShouldNotContain('\n');
        line.ShouldNotContain('\r');
        line.ShouldNotContain('\u0085');
        line.ShouldNotContain('\u2028');
        line.ShouldNotContain('\u2029');
    }

    [Fact]
    public void CreateLogString_WithUserProfilePath_RedactsUserProfilePrefix()
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrWhiteSpace(profile)) return;

        var line = InvokeCreateLogString("INFO", $"Download directory changed to: {profile}\\Games\\Demo.");

        line.ShouldContain("%USERPROFILE%\\Games\\Demo.");
        line.ShouldNotContain(profile);
    }

    [Theory]
    [InlineData("Path: C:\\Users\\Bob\\Games\\a.zip", "C:\\Users\\Bob", "Path: %USERPROFILE%\\Games\\a.zip")]
    [InlineData("Path: c:\\users\\bob\\Games\\a.zip", "C:\\Users\\Bob", "Path: %USERPROFILE%\\Games\\a.zip")]
    [InlineData("Download directory changed to: C:\\Users\\Bob.", "C:\\Users\\Bob", "Download directory changed to: %USERPROFILE%.")]
    [InlineData("Uri: C:/Users/Bob/Games/a.zip", "C:\\Users\\Bob", "Uri: %USERPROFILE%/Games/a.zip")]
    [InlineData("Quoted 'C:\\Users\\Bob'", "C:\\Users\\Bob", "Quoted '%USERPROFILE%'")]
    [InlineData("Other user C:\\Users\\Bobby\\Games", "C:\\Users\\Bob", "Other user C:\\Users\\Bobby\\Games")]
    [InlineData("Domain user C:\\Users\\Bob.Domain\\Games", "C:\\Users\\Bob", "Domain user C:\\Users\\Bob.Domain\\Games")]
    [InlineData("Unrelated C:\\Games\\Demo", "C:\\Users\\Bob", "Unrelated C:\\Games\\Demo")]
    [InlineData("No profile C:\\Users\\Bob", "", "No profile C:\\Users\\Bob")]
    public void RedactUserProfile_ReplacesOnlyExactProfilePrefix(string input, string profile, string expected)
    {
        var actual = Logs.RedactUserProfile(input, profile);

        actual.ShouldBe(expected);
    }

    [Fact]
    public void FormatException_IndentsContinuationLinesAndRedactsUserProfile()
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var message = $"Failed at {profile}\\Games\\foo\n2026-11-30 12:00:00 [INFO] -> Forged";
        var ex = new InvalidOperationException(message);

        var formatted = Logs.FormatException(ex);
        var lines = formatted.Split(Environment.NewLine);

        lines.Length.ShouldBeGreaterThanOrEqualTo(2);
        lines[1].ShouldStartWith("    ");
        if (!string.IsNullOrWhiteSpace(profile))
        {
            formatted.ShouldNotContain(profile);
            formatted.ShouldContain("%USERPROFILE%\\Games\\foo");
        }
    }
}
