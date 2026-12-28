using Velopack;
using Velopack.Locators;
using Velopack.Sources;

namespace LostieLauncher.Services;

public interface IUpdateGateway
{
    public Task<IUpdatePackage?> CheckForUpdatesAsync();
}

public interface IUpdatePackage
{
    public string Version { get; }
    public string? InstalledVersion { get; }
    public Task DownloadAsync();
    public void ApplyAndRestart();
}

public sealed class VelopackUpdateGateway : IUpdateGateway
{
    private const int BufferSize = 80 * 1024;

    private readonly SimpleWebSource _source;
    private readonly IVelopackLocator? _locator;

    public VelopackUpdateGateway(Models.UpdateOptions options)
        : this(options, null)
    {
    }

    internal VelopackUpdateGateway(Models.UpdateOptions options, IVelopackLocator? locator)
    {
        ArgumentNullException.ThrowIfNull(options);
        _source = new SimpleWebSource(options.FeedUrl, new TimeLimitedDownloader(options.CheckTimeout, options.DownloadInactivityTimeout));
        _locator = locator;
    }

    public async Task<IUpdatePackage?> CheckForUpdatesAsync()
    {
        var mgr = new UpdateManager(_source, locator: _locator);
        var updateInfo = await mgr.CheckForUpdatesAsync().ConfigureAwait(false);
        return updateInfo is null ? null : new VelopackUpdatePackage(mgr, updateInfo);
    }

    internal static async Task CopyAsync(Stream content, Stream destination, CancellationTokenSource watchdog, TimeSpan inactivityTimeout, CancellationToken cancelToken)
    {
        var buffer = new byte[BufferSize];

        while (true)
        {
            watchdog.CancelAfter(inactivityTimeout);
            var bytesRead = await content.ReadAsync(buffer, watchdog.Token).ConfigureAwait(false);
            watchdog.CancelAfter(Timeout.InfiniteTimeSpan);
            if (bytesRead <= 0) break;

            await destination.WriteAsync(buffer.AsMemory(0, bytesRead), cancelToken).ConfigureAwait(false);
        }
    }

    private sealed class VelopackUpdatePackage(UpdateManager mgr, UpdateInfo updateInfo) : IUpdatePackage
    {
        public string Version => updateInfo.TargetFullRelease.Version.ToString();

        public string? InstalledVersion => mgr.CurrentVersion?.ToString();

        public Task DownloadAsync() => mgr.DownloadUpdatesAsync(updateInfo);

        public void ApplyAndRestart() => mgr.ApplyUpdatesAndRestart(updateInfo.TargetFullRelease);
    }

    private sealed class TimeLimitedDownloader(TimeSpan checkTimeout, TimeSpan inactivityTimeout) : HttpClientFileDownloader
    {
        public override async Task<string> DownloadString(string url, IDictionary<string, string>? headers, double timeout)
        {
            using var client = CreateHttpClient(headers, timeout);
            using var deadline = new CancellationTokenSource(checkTimeout);
            return await TryDownloadThenLowercase(address => client.GetStringAsync(address, deadline.Token), url).ConfigureAwait(false);
        }

        public override async Task DownloadFile(string url, string targetFile, Action<int> progress, IDictionary<string, string>? headers, double timeout, CancellationToken cancelToken = default)
        {
            using var client = CreateHttpClient(headers, timeout);
            using var watchdog = CancellationTokenSource.CreateLinkedTokenSource(cancelToken);
            await TryDownloadThenLowercase(async address =>
            {
                await DownloadWatchedAsync(client, address, targetFile, watchdog, cancelToken).ConfigureAwait(false);
                return true;
            }, url).ConfigureAwait(false);
        }

        private async Task DownloadWatchedAsync(HttpClient client, string url, string targetFile, CancellationTokenSource watchdog, CancellationToken cancelToken)
        {
            await using var file = File.Create(targetFile);
            watchdog.CancelAfter(inactivityTimeout);
            using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, watchdog.Token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            await using var content = await response.Content.ReadAsStreamAsync(watchdog.Token).ConfigureAwait(false);
            await CopyAsync(content, file, watchdog, inactivityTimeout, cancelToken).ConfigureAwait(false);
        }
    }
}
