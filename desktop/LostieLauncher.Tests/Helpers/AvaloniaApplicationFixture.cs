using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;

namespace LostieLauncher.Tests.Helpers;

public sealed class AvaloniaApplicationFixture : IAsyncLifetime
{
    public HeadlessUnitTestSession Session { get; } = HeadlessUnitTestSession.StartNew(typeof(AvaloniaApplicationFixture), AvaloniaTestIsolationLevel.PerAssembly);

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });

    public async ValueTask InitializeAsync() => await Session.Dispatch(LoadSharedStyles, CancellationToken.None);

    public Task Dispatch(Action action) => Session.Dispatch(action, TestContext.Current.CancellationToken);

    public ValueTask DisposeAsync() => Session.DisposeAsync();

    private static void LoadSharedStyles()
    {
        TestData.SettingsViewModel();
        Application.Current!.FindResource("CloseButtonStyle").ShouldNotBeNull();
    }
}

[CollectionDefinition(Name)]
public sealed class AvaloniaCollection : ICollectionFixture<AvaloniaApplicationFixture>
{
    public const string Name = "Avalonia Application";
}
