using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http;

namespace LostieLauncher.Utils;

internal sealed class DisallowedUrlException(string message) : InvalidOperationException(message);

internal sealed class AllowedHostRedirectHandler(AllowedHosts allowedHosts, int maxRedirects = AllowedHostRedirectHandler.DefaultMaxRedirects) : DelegatingHandler
{
    internal const int DefaultMaxRedirects = 5;

    private readonly AllowedHosts _allowedHosts = allowedHosts ?? throw new ArgumentNullException(nameof(allowedHosts));
    private readonly int _maxRedirects = maxRedirects >= 0 ? maxRedirects : throw new ArgumentOutOfRangeException(nameof(maxRedirects));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateUri(request.RequestUri, isRedirect: false);

        var currentRequest = request;
        var redirects = 0;

        try
        {
            while (true)
            {
                var response = await base.SendAsync(currentRequest, cancellationToken).ConfigureAwait(false);
                if (!IsRedirectStatus(response.StatusCode) || response.Headers.Location is not { } location)
                    return response;

                var statusCode = response.StatusCode;
                response.Dispose();

                if (redirects >= _maxRedirects)
                    throw new DisallowedUrlException("Too many redirects.");

                if (!TryResolveRedirectUri(currentRequest.RequestUri!, location, out var nextUri))
                    throw new DisallowedUrlException("Redirect target could not be resolved.");

                ValidateUri(nextUri, isRedirect: true);

                var nextRequest = CreateRedirectRequest(currentRequest, nextUri, statusCode);
                if (!ReferenceEquals(currentRequest, request))
                    currentRequest.Dispose();

                currentRequest = nextRequest;
                redirects++;
            }
        }
        catch
        {
            if (!ReferenceEquals(currentRequest, request))
                currentRequest.Dispose();
            throw;
        }
    }

    private void ValidateUri(Uri? uri, bool isRedirect)
    {
        var subject = isRedirect ? "Redirect" : "Request";
        if (uri is null || !uri.IsAbsoluteUri)
            throw new DisallowedUrlException($"{subject} URL must be an absolute HTTPS URI.");

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            throw new DisallowedUrlException($"{subject} scheme '{uri.Scheme}' is not allowed.");

        if (!string.IsNullOrEmpty(uri.UserInfo))
            throw new DisallowedUrlException($"{subject} URL with embedded credentials is not allowed.");

        if (!_allowedHosts.Allows(uri.Host))
            throw new DisallowedUrlException($"{subject} host '{uri.Host}' is not allowed.");
    }

    private static bool IsRedirectStatus(HttpStatusCode statusCode) => statusCode is
        HttpStatusCode.MovedPermanently or
        HttpStatusCode.Found or
        HttpStatusCode.SeeOther or
        HttpStatusCode.TemporaryRedirect or
        HttpStatusCode.PermanentRedirect;

    private static bool TryResolveRedirectUri(Uri currentUri, Uri location, [NotNullWhen(true)] out Uri? nextUri)
    {
        if (location.IsAbsoluteUri)
        {
            nextUri = location;
            return true;
        }

        return Uri.TryCreate(currentUri, location, out nextUri);
    }

    private static HttpRequestMessage CreateRedirectRequest(HttpRequestMessage currentRequest, Uri nextUri, HttpStatusCode statusCode)
    {
        var nextMethod = GetRedirectMethod(currentRequest.Method, statusCode);
        var nextRequest = new HttpRequestMessage(nextMethod, nextUri)
        {
            Version = currentRequest.Version,
            VersionPolicy = currentRequest.VersionPolicy
        };

        var sameOrigin = string.Equals(currentRequest.RequestUri?.Host, nextUri.Host, StringComparison.OrdinalIgnoreCase)
            && currentRequest.RequestUri?.Port == nextUri.Port;

        foreach (var header in currentRequest.Headers)
        {
            if (string.Equals(header.Key, "Host", StringComparison.OrdinalIgnoreCase)) continue;
            if (!sameOrigin && IsSensitiveCrossOriginHeader(header.Key)) continue;
            nextRequest.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        return nextRequest;
    }

    private static HttpMethod GetRedirectMethod(HttpMethod currentMethod, HttpStatusCode statusCode) => statusCode switch
    {
        HttpStatusCode.SeeOther when currentMethod != HttpMethod.Get && currentMethod != HttpMethod.Head => HttpMethod.Get,
        HttpStatusCode.MovedPermanently or HttpStatusCode.Found when currentMethod == HttpMethod.Post => HttpMethod.Get,
        _ => currentMethod
    };

    private static bool IsSensitiveCrossOriginHeader(string name) =>
        string.Equals(name, "Authorization", StringComparison.OrdinalIgnoreCase)
        || string.Equals(name, "Proxy-Authorization", StringComparison.OrdinalIgnoreCase)
        || string.Equals(name, "Cookie", StringComparison.OrdinalIgnoreCase);
}
