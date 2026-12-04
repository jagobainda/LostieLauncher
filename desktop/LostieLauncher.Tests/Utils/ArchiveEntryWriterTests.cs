using LostieLauncher.Models;
using LostieLauncher.Utils;

namespace LostieLauncher.Tests.Utils;

public sealed class ArchiveEntryWriterTests
{
    [Theory]
    [InlineData(10, 100, 100)]
    [InlineData(100, 1, 1)]
    public void Copy_WhenNextEntryWouldExceedSharedBudget_RejectsBeforeWriting(
        long maxExpandedBytes, int maxCompressionRatio, long ratioThreshold)
    {
        var limits = new ArchiveExtractionLimits(MaxExpandedBytes: maxExpandedBytes,
            MaxCompressionRatio: maxCompressionRatio, CompressionRatioThresholdBytes: ratioThreshold);
        var writer = new ArchiveEntryWriter(archiveBytes: 10, limits);
        using var firstEntry = new MemoryStream(new byte[6]);
        using var secondEntry = new MemoryStream(new byte[5]);
        using var firstOutput = new MemoryStream();
        using var secondOutput = new MemoryStream();
        writer.Copy(firstEntry, firstOutput, _ => { }, default);

        Should.Throw<InvalidDataException>(() => writer.Copy(secondEntry, secondOutput, _ => { }, default));

        firstOutput.Length.ShouldBe(6);
        secondOutput.Length.ShouldBe(0);
    }
}
