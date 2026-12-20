using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Platform;
using LostieLauncher.Views;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace LostieLauncher.Tests.Views;

[Collection(AvaloniaCollection.Name)]
public class SplashWindowTests(AvaloniaApplicationFixture fixture)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    [Fact]
    public Task Show_WithTransparency_FinishesTheIntroAndThenLeavesBeforeClosing() => DispatchAsync(async () =>
    {
        var clock = Stopwatch.StartNew();
        var introFinishedAt = TimeSpan.Zero;
        var visibleAtTheEndOfTheIntro = false;
        SplashWindow? splash = null;
        splash = new SplashWindow(() =>
        {
            introFinishedAt = clock.Elapsed;
            visibleAtTheEndOfTheIntro = splash!.IsVisible && splash.Root.Opacity == 1;
        });

        await ShowUntilClosedAsync(splash);

        visibleAtTheEndOfTheIntro.ShouldBeTrue();
        introFinishedAt.ShouldBeGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(950));
        (clock.Elapsed - introFinishedAt).ShouldBeGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(450));
        splash.Root.Opacity.ShouldBe(0);
        TranslationOf(splash.SplashIcon).ShouldBeLessThan(-splash.SplashIcon.Bounds.Height);
    });

    [Fact]
    public Task Show_WithoutTransparency_ClosesWithoutFading() => DispatchAsync(async () =>
    {
        var introFinished = false;
        var splash = new SplashWindow(() => introFinished = true) { TransparencyLevelHint = [WindowTransparencyLevel.None] };

        await ShowUntilClosedAsync(splash);

        introFinished.ShouldBeTrue();
        splash.Root.Opacity.ShouldBe(1);
        TranslationOf(splash.SplashIcon).ShouldBe(0);
    });

    [Fact]
    public Task Constructor_WhenCalled_LimitsTheWindowToTheWorkArea() => fixture.Dispatch(() =>
    {
        var splash = new SplashWindow();
        var workArea = splash.Screens.Primary!.WorkingArea;

        (splash.MaxWidth, splash.MaxHeight).ShouldBe((workArea.Width, workArea.Height));
    });

    [Fact]
    public Task Root_WhenHalfFaded_FadesOverlappingShapesAsOneImage() => fixture.Dispatch(() =>
    {
        var splash = new SplashWindow();
        splash.Root.Opacity = 0.5;
        splash.Show();

        var face = PixelOf(splash, new Point(30, 26));

        ((int)face.A).ShouldBeInRange(126, 129);
        splash.Close();
    });

    [Fact]
    public Task SplashIcon_WhenAnEmberRisesAboveIt_DoesNotClipIt() => fixture.Dispatch(() =>
    {
        var splash = new SplashWindow();
        var transform = (TransformGroup)splash.Ember5.RenderTransform!;
        transform.Children[0] = new ScaleTransform(1, 1);
        transform.Children[1] = new TranslateTransform(0, -16);
        splash.Show();

        PixelOf(splash, new Point(24, -10)).ShouldBe(Color.Parse("#EC6A42"));
        splash.Close();
    });

    private static Color PixelOf(SplashWindow splash, Point iconPoint)
    {
        using var frame = splash.CaptureRenderedFrame()!;
        var position = splash.SplashIcon.TranslatePoint(iconPoint * 2, splash)!.Value;
        var pixel = new byte[4];
        using var buffer = frame.Lock();
        Marshal.Copy(buffer.Address + ((int)position.Y * buffer.RowBytes) + ((int)position.X * 4), pixel, 0, 4);
        return buffer.Format == PixelFormat.Rgba8888
            ? Color.FromArgb(pixel[3], pixel[0], pixel[1], pixel[2])
            : Color.FromArgb(pixel[3], pixel[2], pixel[1], pixel[0]);
    }

    private static double TranslationOf(Visual visual) => visual.RenderTransform!.Value.M32;

    private static async Task ShowUntilClosedAsync(Window window)
    {
        var closed = new TaskCompletionSource();
        window.Closed += (_, _) => closed.SetResult();
        window.Show();
        await closed.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
    }

    private Task DispatchAsync(Func<Task> action) => fixture.Session.Dispatch(async () =>
    {
        await action();
        return true;
    }, TestContext.Current.CancellationToken);
}
