using Avalonia.Media.Imaging;
using System.Collections.Concurrent;

namespace LostieLauncher.Services;

public interface IRemoteImageLoader
{
    public Task<Bitmap?> LoadAsync(Uri uri);
}

internal sealed class RemoteImageLoader(IHttpClientFactory httpClientFactory) : IRemoteImageLoader
{
    private const int MaxImageBytes = 10 * 1024 * 1024;

    private readonly ConcurrentDictionary<Uri, Lazy<Task<Bitmap?>>> _images = new();

    public Task<Bitmap?> LoadAsync(Uri uri) => _images.GetOrAdd(uri, key => new Lazy<Task<Bitmap?>>(() => DownloadAsync(key))).Value;

    private async Task<Bitmap?> DownloadAsync(Uri uri)
    {
        try
        {
            using var client = httpClientFactory.CreateClient("Content");
            client.MaxResponseContentBufferSize = MaxImageBytes;
            var content = await client.GetByteArrayAsync(uri).ConfigureAwait(false);
            using var stream = new MemoryStream(content);
            return new Bitmap(stream);
        }
        catch (Exception ex)
        {
            _images.TryRemove(uri, out _);
            Logs.NetworkFailureLogManager(ex, $"Image download from {uri}", "leaving its space empty");
            return null;
        }
    }
}
