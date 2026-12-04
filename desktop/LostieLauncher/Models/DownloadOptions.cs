namespace LostieLauncher.Models;

public record DownloadOptions(string BaseUrl)
{
    internal TimeSpan CacheMaxAge { get; init; } = TimeSpan.FromDays(14);
    internal int MaxSpecialConfigBytes { get; init; } = 64 * 1024;
    internal int MaxResumeMetadataBytes { get; init; } = 2 * 1024 * 1024;
    internal ArchiveExtractionLimits ExtractionLimits { get; init; } = ArchiveExtractionLimits.Default;
}

internal sealed record ArchiveExtractionLimits(
    int MaxEntries = 200_000,
    long MaxExpandedBytes = 16L * 1024 * 1024 * 1024,
    int MaxCompressionRatio = 100,
    long CompressionRatioThresholdBytes = 100L * 1024 * 1024)
{
    internal static ArchiveExtractionLimits Default { get; } = new();
}
