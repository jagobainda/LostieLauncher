using LostieLauncher.Core;
using LostieLauncher.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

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

        using var response = await client.GetAsync($"https://cdn.test/{secretKey}/game.config");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        loggerProvider.Messages.ShouldBeEmpty();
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
