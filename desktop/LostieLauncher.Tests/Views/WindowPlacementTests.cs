using Avalonia;
using Avalonia.Controls;
using LostieLauncher.Views;

namespace LostieLauncher.Tests.Views;

[Collection(AvaloniaCollection.Name)]
public class WindowPlacementTests(AvaloniaApplicationFixture fixture)
{
    [Fact]
    public Task MoveToScreenUnderCursor_WithAWindowLargerThanTheWorkArea_LimitsItsSize() => fixture.Dispatch(() =>
    {
        var window = new Window { Width = 5000, Height = 5000, MinWidth = 4000, MinHeight = 4000, Position = new PixelPoint(300, 200) };
        var workArea = window.Screens.Primary!.WorkingArea;

        window.MoveToScreenUnderCursor();
        window.Show();

        window.Position.ShouldBe(workArea.Position);
        (window.Bounds.Width, window.Bounds.Height).ShouldBe((workArea.Width, workArea.Height));
        window.Close();
    });

    [Fact]
    public Task MoveToScreenUnderCursor_WithAWindowThatFits_KeepsItsSize() => fixture.Dispatch(() =>
    {
        var window = new Window { Width = 400, Height = 300, MaxWidth = 500 };

        window.MoveToScreenUnderCursor();
        window.Show();

        (window.Bounds.Width, window.Bounds.Height, window.MaxWidth).ShouldBe((400, 300, 500));
        window.Close();
    });
}
