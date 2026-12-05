using LostieLauncher.Utils;

namespace LostieLauncher.Tests.Utils;

public class StartupWindowPolicyTests
{
    [Theory]
    [InlineData(false, true, true)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    [InlineData(false, false, true)]
    public void ShouldShowOnStartup_ForMinimizedAndWelcomeStates_ReturnsExpectedVisibility(bool startMinimized, bool hasSeenWelcome, bool expected)
    {
        var show = StartupWindowPolicy.ShouldShowOnStartup(startMinimized: startMinimized, hasSeenWelcome: hasSeenWelcome);

        show.ShouldBe(expected);
    }
}
