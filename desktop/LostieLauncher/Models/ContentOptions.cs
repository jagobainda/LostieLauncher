namespace LostieLauncher.Models;

public record ContentOptions(string ContentEndpoint, string NotificationsEndpoint, string FlagEndpoint)
{
    internal int MaxRemoteJsonBytes { get; init; } = 2 * 1024 * 1024;
    internal int MaxLocalJsonBytes { get; init; } = 2 * 1024 * 1024;
}
