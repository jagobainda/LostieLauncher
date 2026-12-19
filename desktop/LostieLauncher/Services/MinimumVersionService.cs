using LostieLauncher.Models;
using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace LostieLauncher.Services;

public interface IMinimumVersionService
{
    public Task<string?> GetMinimumVersionAsync();
}

public sealed class MinimumVersionService(IHttpClientFactory httpClientFactory, UpdateOptions options) : IMinimumVersionService
{
    public async Task<string?> GetMinimumVersionAsync()
    {
        try
        {
            using var client = httpClientFactory.CreateClient("Content");
            client.MaxResponseContentBufferSize = options.MaxMinimumVersionBytes;
            using var response = await client.GetAsync(options.MinimumVersionUrl).ConfigureAwait(false);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                Logs.DebugLogManager("No minimum launcher version is published.");
                return null;
            }

            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            return JsonSerializer.Deserialize<MinimumVersionDto>(json, JsonSerializerOptions.Web)?.MinimumVersion;
        }
        catch (Exception ex)
        {
            Logs.NetworkFailureLogManager(ex, "Minimum version request", "treating the update as optional");
            return null;
        }
    }

    private sealed record MinimumVersionDto(string? MinimumVersion);
}
