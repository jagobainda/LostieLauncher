using LostieLauncher.Utils;

namespace LostieLauncher.Tests.Utils;

public class TrayDoubleClickDetectorTests
{
    private const uint DoubleClickTime = 500;

    [Theory]
    [InlineData(new long[] { 0 }, new[] { false })]
    [InlineData(new long[] { 0, 120 }, new[] { false, true })]
    [InlineData(new long[] { 0, 500 }, new[] { false, true })]
    [InlineData(new long[] { 0, 501 }, new[] { false, false })]
    [InlineData(new long[] { 0, 501, 700 }, new[] { false, false, true })]
    [InlineData(new long[] { 0, 120, 240 }, new[] { false, true, false })]
    [InlineData(new long[] { 0, 120, 240, 360 }, new[] { false, true, false, true })]
    public void RegisterClick_ReportsADoubleClickOnlyForPairsWithinTheDoubleClickTime(long[] clickTimes, bool[] expected)
    {
        var times = new Queue<long>(clickTimes);
        var sut = new TrayDoubleClickDetector(times.Dequeue, () => DoubleClickTime);

        var results = clickTimes.Select(_ => sut.RegisterClick()).ToArray();

        results.ShouldBe(expected);
    }
}
