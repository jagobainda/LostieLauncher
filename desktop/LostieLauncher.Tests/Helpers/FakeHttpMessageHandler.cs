using System.Text;

namespace LostieLauncher.Tests.Helpers;

public sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly List<Func<HttpRequestMessage, HttpResponseMessage?>> _matchers = [];
    private readonly List<Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage?>>> _asyncMatchers = [];

    public List<HttpRequestMessage> Requests { get; } = [];

    public Func<HttpRequestMessage, HttpResponseMessage> DefaultResponder { get; set; } =
        _ => new HttpResponseMessage(HttpStatusCode.NotFound);

    public FakeHttpMessageHandler RespondWithJson(
        string urlSubstring,
        string json,
        HttpStatusCode statusCode = HttpStatusCode.OK,
        HttpMethod? method = null)
    {
        _matchers.Add(req =>
        {
            if (method is not null && req.Method != method) return null;
            if (req.RequestUri is null || !req.RequestUri.ToString().Contains(urlSubstring, StringComparison.OrdinalIgnoreCase)) return null;

            return new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        });
        return this;
    }

    public FakeHttpMessageHandler RespondWithStatus(
        string urlSubstring,
        HttpStatusCode statusCode,
        HttpMethod? method = null)
    {
        _matchers.Add(req =>
        {
            if (method is not null && req.Method != method) return null;
            if (req.RequestUri is null || !req.RequestUri.ToString().Contains(urlSubstring, StringComparison.OrdinalIgnoreCase)) return null;

            return new HttpResponseMessage(statusCode);
        });
        return this;
    }

    public FakeHttpMessageHandler Respond(Func<HttpRequestMessage, HttpResponseMessage?> matcher)
    {
        _matchers.Add(matcher);
        return this;
    }

    public FakeHttpMessageHandler RespondAsync(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage?>> matcher)
    {
        _asyncMatchers.Add(matcher);
        return this;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);

        foreach (var matcher in _matchers)
        {
            var response = matcher(request);
            if (response is not null) return response;
        }

        foreach (var matcher in _asyncMatchers)
        {
            var response = await matcher(request, cancellationToken);
            if (response is not null) return response;
        }

        return DefaultResponder(request);
    }
}
