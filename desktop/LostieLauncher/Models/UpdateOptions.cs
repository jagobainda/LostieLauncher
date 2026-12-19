namespace LostieLauncher.Models;

public record UpdateOptions(string FeedUrl, string MinimumVersionUrl)
{
    internal int MaxMinimumVersionBytes { get; init; } = 4 * 1024;
}
