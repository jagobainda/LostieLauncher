namespace LostieLauncher.Models;

public record UpdateOptions(string FeedUrl, string MinimumVersionUrl)
{
    internal int MaxMinimumVersionBytes { get; init; } = 4 * 1024;
    internal TimeSpan CheckTimeout { get; init; } = TimeSpan.FromSeconds(30);
    internal TimeSpan DownloadInactivityTimeout { get; init; } = TimeSpan.FromSeconds(60);
}
