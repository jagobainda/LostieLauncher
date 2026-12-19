using LostieLauncher.Core;
using LostieLauncher.Models;
using LostieLauncher.Services;
using LostieLauncher.Utils;
using LostieLauncher.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LostieLauncher.Tests.Core;

public sealed class DependencyInjectionTests
{
    [Fact]
    public async Task RegisterServices_RegistersFileInstalledGameManifestStore()
    {
        var services = DependencyInjection.RegisterServices(new ServiceCollection());
        await using var provider = services.BuildServiceProvider();

        var store = provider.GetRequiredService<IInstalledGameManifestStore>();

        store.ShouldBeOfType<FileInstalledGameManifestStore>();
    }

    [Fact]
    public async Task RegisterServices_ConfiguresMandatoryUpdates()
    {
        var services = DependencyInjection.RegisterServices(new ServiceCollection());
        await using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IUpdateService>().ShouldBeOfType<UpdateService>();
        provider.GetRequiredService<ILauncherActivity>().ShouldBeSameAs(provider.GetRequiredService<GlobalViewModel>());
        provider.GetRequiredService<UpdateOptions>().MinimumVersionUrl.ShouldBe("https://ericlostie-launcher.jagoba.dev/public/installer/minimum-version.json");
    }

    [Theory]
    [InlineData("Content")]
    [InlineData("SecurityFlag")]
    [InlineData("Download")]
    public async Task RegisterServices_FirstPartyHttpClients_DisableAutomaticRedirectsOnPrimaryHandler(string clientName)
    {
        var services = DependencyInjection.RegisterServices(new ServiceCollection());
        await using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptionsMonitor<HttpClientFactoryOptions>>().Get(clientName);
        var builder = new InspectableHttpMessageHandlerBuilder(clientName, provider);

        foreach (var configure in options.HttpMessageHandlerBuilderActions)
            configure(builder);

        var primary = builder.PrimaryHandler.ShouldBeOfType<SocketsHttpHandler>();
        primary.AllowAutoRedirect.ShouldBeFalse();
        if (clientName == "Download")
            primary.ConnectTimeout.ShouldBe(TimeSpan.FromSeconds(20));
    }

    [Theory]
    [InlineData("Content")]
    [InlineData("SecurityFlag")]
    [InlineData("Download")]
    public async Task RegisterServices_FirstPartyHttpClients_AllowRedirectsBetweenFirstPartyHostsAndBlockExternalHosts(string clientName)
    {
        var handler = new FakeHttpMessageHandler().Respond(req => req.RequestUri!.AbsoluteUri switch
        {
            "https://ericlostie-launcher.jagoba.dev/to-cdn" => CreateRedirect("https://cdn.jagoba.dev/final"),
            "https://ericlostie-launcher.jagoba.dev/to-evil" => CreateRedirect("https://evil.example/payload"),
            "https://ericlostie-launcher.jagoba.dev/to-http" => CreateRedirect("http://cdn.jagoba.dev/downgrade"),
            _ => new HttpResponseMessage(HttpStatusCode.OK)
        });
        var services = DependencyInjection.RegisterServices(new ServiceCollection());
        services.AddHttpClient(clientName).ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();
        var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient(clientName);

        using var allowed = await client.GetAsync("https://ericlostie-launcher.jagoba.dev/to-cdn");
        await Should.ThrowAsync<DisallowedUrlException>(() => client.GetAsync("https://ericlostie-launcher.jagoba.dev/to-evil"));
        await Should.ThrowAsync<DisallowedUrlException>(() => client.GetAsync("https://ericlostie-launcher.jagoba.dev/to-http"));
        await Should.ThrowAsync<DisallowedUrlException>(() => client.GetAsync("https://evil.example/direct"));

        allowed.StatusCode.ShouldBe(HttpStatusCode.OK);
        handler.Requests.ShouldNotContain(req => req.RequestUri!.Host == "evil.example");
        handler.Requests.ShouldNotContain(req => req.RequestUri!.Scheme == Uri.UriSchemeHttp);
    }

    private static HttpResponseMessage CreateRedirect(string location)
    {
        var response = new HttpResponseMessage(HttpStatusCode.Found);
        response.Headers.TryAddWithoutValidation("Location", location);
        return response;
    }

    [Theory]
    [InlineData("Content")]
    [InlineData("SecurityFlag")]
    [InlineData("Download")]
    [InlineData("TwitchPreview")]
    public async Task RegisterServices_NamedHttpClients_DoNotLogRequestUrisEvenWhenLoggingProviderIsRegistered(string clientName)
    {
        const string secretKey = "SECR-1234-ABCD-5678-WXYZ";
        var loggerProvider = new RecordingLoggerProvider();
        var services = DependencyInjection.RegisterServices(new ServiceCollection());
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Trace).AddProvider(loggerProvider));
        services.AddHttpClient(clientName)
            .ConfigurePrimaryHttpMessageHandler(() => new FakeHttpMessageHandler().Respond(_ => new HttpResponseMessage(HttpStatusCode.OK)));

        await using var provider = services.BuildServiceProvider();
        var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient(clientName);

        using var response = await client.GetAsync($"https://cdn.jagoba.dev/{secretKey}/game.config");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        loggerProvider.Messages.ShouldBeEmpty();
    }

    private sealed class InspectableHttpMessageHandlerBuilder(string name, IServiceProvider services) : HttpMessageHandlerBuilder
    {
        public override string? Name { get; set; } = name;
        public override HttpMessageHandler PrimaryHandler { get; set; } = new HttpClientHandler();
        public override IList<DelegatingHandler> AdditionalHandlers { get; } = [];
        public override IServiceProvider Services { get; } = services;

        public override HttpMessageHandler Build() => CreateHandlerPipeline(PrimaryHandler, AdditionalHandlers);
    }

    private sealed class RecordingLoggerProvider : ILoggerProvider
    {
        public List<string> Messages { get; } = [];

        public ILogger CreateLogger(string categoryName) => new RecordingLogger(Messages);

        public void Dispose()
        {
        }

        private sealed class RecordingLogger(List<string> messages) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
                messages.Add(formatter(state, exception));
        }
    }
}
