using Avalonia;
using Avalonia.Headless;

namespace LostieLauncher.Tests.Helpers;

public sealed class AvaloniaApplicationFixture : IAsyncDisposable
{
    public HeadlessUnitTestSession Session { get; } = HeadlessUnitTestSession.StartNew(typeof(AvaloniaApplicationFixture), AvaloniaTestIsolationLevel.PerAssembly);

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });

    public Task Dispatch(Action action) => Session.Dispatch(action, TestContext.Current.CancellationToken);

    public ValueTask DisposeAsync() => Session.DisposeAsync();
}

[CollectionDefinition(Name)]
public sealed class AvaloniaCollection : ICollectionFixture<AvaloniaApplicationFixture>
{
    public const string Name = "Avalonia Application";
}
