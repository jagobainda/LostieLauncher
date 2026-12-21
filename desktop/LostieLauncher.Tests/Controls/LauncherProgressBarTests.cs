using LostieLauncher.Controls;

namespace LostieLauncher.Tests.Controls;

public class LauncherProgressBarTests
{
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(0, 1, 200)]
    [InlineData(0, 2.88, 576)]
    [InlineData(0, 3.5, 576)]
    [InlineData(0, 3.88, -120)]
    [InlineData(0, 4, -96)]
    [InlineData(0, 7.36, 576)]
    [InlineData(-120, 0, -120)]
    [InlineData(-120, 3.48, 576)]
    [InlineData(-120, 4.48, -120)]
    [InlineData(576, 0, -120)]
    public void GlowOffset_LikeTheWpfProgressBar_SweepsAt200PixelsPerSecondAndPausesOneSecond(double from, double seconds, double offset) =>
        LauncherProgressBar.GlowOffset(456, 120, from, TimeSpan.FromSeconds(seconds)).ShouldBe(offset, 1e-6);
}
