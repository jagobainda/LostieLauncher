using LostieLauncher.Utils;

namespace LostieLauncher.Tests.Utils;

public class ShutdownWarningPolicyTests
{
    [Theory]
    [InlineData(false, false, ShutdownWarning.None)]
    [InlineData(true, false, ShutdownWarning.Download)]
    [InlineData(false, true, ShutdownWarning.Game)]
    [InlineData(true, true, ShutdownWarning.Both)]
    public void Decide_ForDownloadAndGameStates_ReturnsExpectedWarning(bool isDownloading, bool isGameRunning, ShutdownWarning expected)
    {
        var warning = ShutdownWarningPolicy.Decide(isDownloading: isDownloading, isGameRunning: isGameRunning);

        warning.ShouldBe(expected);
    }
}
