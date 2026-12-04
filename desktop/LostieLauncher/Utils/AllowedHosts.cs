namespace LostieLauncher.Utils;

internal sealed class AllowedHosts
{
    private readonly HashSet<string> _hosts;

    public AllowedHosts(IEnumerable<string> hosts)
    {
        ArgumentNullException.ThrowIfNull(hosts);
        _hosts = new HashSet<string>(
            hosts.Where(host => !string.IsNullOrWhiteSpace(host)).Select(host => host.Trim()),
            StringComparer.OrdinalIgnoreCase);
    }

    public bool Allows(string? host) =>
        !string.IsNullOrWhiteSpace(host) && _hosts.Contains(host);
}
