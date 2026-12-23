using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LostieLauncher.Controls;
using LostieLauncher.Models;
using LostieLauncher.Utils;
using LostieLauncher.Views;

namespace LostieLauncher.Tests.Controls;

[Collection(AvaloniaCollection.Name)]
public class LinkTextBlockTests(AvaloniaApplicationFixture fixture)
{
    private const string RefusedUrl = "http://refused.example/";
    private const string LongLink = "first-part-of-the-link/second-part-of-the-link/third-part";

    [Fact]
    public Task AddLink_WhenItWraps_IsASingleControlOverEveryLineOfTheLink() => fixture.Dispatch(() =>
    {
        var (window, text) = Show("Before ", LongLink, " after");

        var link = text.Links.ShouldHaveSingleItem();
        var lines = Lines(text, link);
        bool IsOver(Point point)
        {
            window.MouseMove(text.TranslatePoint(point, window)!.Value);
            return link.IsPointerOver;
        }

        lines.Count.ShouldBe(2);
        link.Bounds.ShouldBe(lines[0].Union(lines[1]));
        lines.Select(line => IsOver(line.Center)).ShouldBe([true, true]);
        IsOver(new Point(lines[0].X - 5, lines[0].Center.Y)).ShouldBeFalse();
        IsOver(new Point(lines[1].Right + 5, lines[1].Center.Y)).ShouldBeFalse();
        window.Close();
    });

    [Fact]
    public Task Link_WhenAnInheritedPropertyMovesTheText_StaysOverIt() => fixture.Dispatch(() =>
    {
        var (window, text) = Show("A paragraph before the ", "link", "");
        var link = text.Links.Single();
        var misplaced = new List<string>();

        for (var width = 60; width < 320; width++)
        {
            text.Width = width;
            Apply("initial", TextAlignment.Left, FontWeight.Normal);
            Apply("weight", TextAlignment.Left, FontWeight.SemiBold);
            Apply("alignment", TextAlignment.Right, FontWeight.SemiBold);
        }

        misplaced.ShouldBeEmpty();
        window.Close();

        void Apply(string step, TextAlignment alignment, FontWeight weight)
        {
            TextBlock.SetTextAlignment(text, alignment);
            TextElement.SetFontWeight(text, weight);
            window.UpdateLayout();
            if (link.Bounds != Lines(text, link).Aggregate(default(Rect), (whole, line) => whole.Union(line))) misplaced.Add($"{step} at {text.Width}");
        }
    });

    [Fact]
    public Task AddLink_DoesNotChangeTheHeightNorTheTextOfTheParagraph() => fixture.Dispatch(() =>
    {
        var (window, text) = Show("Before ", LongLink, " after");
        var plain = new LinkTextBlock { UseLayoutRounding = false, Width = text.Width };
        plain.AddText([new Run($"Before {LongLink} after")]);

        plain.Measure(Size.Infinity);

        text.Bounds.Height.ShouldBe(plain.DesiredSize.Height);
        string.Concat(Runs(text).Select(run => run.Text)).ShouldBe($"Before {LongLink} after");
        window.Close();
    });

    [Fact]
    public Task Link_WhenThePointerIsOverAnyLine_ChangesTheColorOfAllItsText() => fixture.Dispatch(() =>
    {
        var (window, text) = Show("Before ", LongLink, " after");
        var link = text.Links.Single();
        var runs = Runs(text);
        var normal = runs.Select(run => run.Foreground).ToList();

        window.MouseMove(text.TranslatePoint(Lines(text, link)[1].Center, window)!.Value);

        normal[1].ShouldBeSameAs(window.FindResource("PrimaryFgBrush"));
        runs[1].Foreground.ShouldBeSameAs(window.FindResource("PrimaryFgHoverBrush"));
        runs[1].TextDecorations.ShouldBe(TextDecorations.Underline);
        (runs[0].Foreground, runs[2].Foreground).ShouldBe((normal[0], normal[2]));
        link.Cursor!.ToString().ShouldBe(nameof(StandardCursorType.Hand));
        window.MouseMove(default);
        runs[1].Foreground.ShouldBeSameAs(normal[1]);
        window.Close();
    });

    [Fact]
    public Task Link_WhenClickedOnAnyLineOrActivatedWithEnter_OpensItsUrlOnce() => fixture.Dispatch(() =>
    {
        var (window, text) = Show("Before ", LongLink, " after");
        var link = text.Links.Single();
        var points = Lines(text, link).Select(line => text.TranslatePoint(line.Center, window)!.Value).ToList();

        OpenedBy(() => Click(window, points[0], points[0])).ShouldBe(1);
        OpenedBy(() => Click(window, points[1], points[1])).ShouldBe(1);
        OpenedBy(() => Click(window, points[0], points[1])).ShouldBe(1);
        link.IsFocused.ShouldBeTrue();
        OpenedBy(() => Press(window, Key.Enter)).ShouldBe(1);
        OpenedBy(() => Press(window, Key.Space)).ShouldBe(0);
        OpenedBy(() => Click(window, points[0], points[0], MouseButton.Right)).ShouldBe(0);
        OpenedBy(() => Click(window, points[0], points[0], MouseButton.Middle)).ShouldBe(0);
        OpenedBy(() => Click(window, points[0], default)).ShouldBe(0);
        OpenedBy(() => Click(window, default, points[0])).ShouldBe(0);
        window.Close();
    });

    [Fact]
    public Task Tab_StopsOnceInEachLink() => fixture.Dispatch(() =>
    {
        var (window, text) = Show("Before ", LongLink, " after ");
        AddLink(text, "other-link");
        window.UpdateLayout();
        var visited = new List<object?>();

        for (var i = 0; i < 3; i++)
        {
            Press(window, Key.Tab);
            visited.Add(window.FocusManager!.GetFocusedElement());
        }

        visited.ShouldBe([.. text.Links, text.Links.First()]);
        window.Close();
    });

    [Fact]
    public Task Link_WhenFocusedWithTheKeyboard_MarksEveryLineAndNothingElse() => fixture.Dispatch(() =>
    {
        var (window, text) = Show("Before ", LongLink, " after");
        var link = text.Links.Single();
        var lines = Lines(text, link).Select(line => line.Translate((Vector)text.TranslatePoint(default, window)!.Value)).ToList();
        var before = Capture(window);

        Press(window, Key.Tab);
        var changed = Differences(before, Capture(window));

        link.FocusAdorner.ShouldBeNull();
        foreach (var line in lines) changed.Count(point => line.Contains(point)).ShouldBeGreaterThan(20);
        changed.ShouldAllBe(point => lines.Any(line => line.Inflate(1).Contains(point)));
        window.Close();
    });

    [Fact]
    public Task Link_WhenFocusedWithTheMouse_ShowsNoFocusMark() => fixture.Dispatch(() =>
    {
        var (window, text) = Show("Before ", LongLink, " after");
        var link = text.Links.Single();
        var point = text.TranslatePoint(Lines(text, link)[0].Center, window)!.Value;

        Click(window, point, default);

        link.IsFocused.ShouldBeTrue();
        link.BorderBrush.ShouldBeNull();
        window.Close();
    });

    [Fact]
    public Task AutomationPeer_AnnouncesOneTextWithOneHyperlinkPerLink() => fixture.Dispatch(() =>
    {
        var (window, text) = Show("Before ", LineBreakHints.Add("a/2026(b)"), " after", "a/2026(b)");

        var peer = ControlAutomationPeer.CreatePeerForElement(text);
        var link = peer.GetChildren().ShouldHaveSingleItem();

        (peer.GetAutomationControlType(), peer.GetName()).ShouldBe((AutomationControlType.Text, "Before a/2026(b) after"));
        (link.GetAutomationControlType(), link.GetName(), link.GetHelpText()).ShouldBe((AutomationControlType.Hyperlink, "a/2026(b)", RefusedUrl));
        link.IsKeyboardFocusable().ShouldBeTrue();
        OpenedBy(() => link.GetProvider<IInvokeProvider>().ShouldNotBeNull().Invoke()).ShouldBe(1);
        window.Close();
    });

    [Fact]
    public Task ToolTip_WithALongUrl_ShowsItWholeInOneLine() => fixture.Dispatch(() =>
    {
        var (window, text) = Show("Before ", LongLink, " after");
        var link = text.Links.Single();
        var url = $"https://lostie.example/{string.Concat(Enumerable.Repeat("long-path/", 6))}";
        ((ToolTip)ToolTip.GetTip(link)!).Content = url;

        ToolTip.SetIsOpen(link, true);
        window.UpdateLayout();
        var toolTip = window.GetVisualDescendants().OfType<ToolTip>().ShouldHaveSingleItem();
        var shown = toolTip.GetVisualDescendants().OfType<TextBlock>().ShouldHaveSingleItem();

        (shown.Text, shown.TextLayout.TextLines.Count).ShouldBe((url, 1));
        shown.Bounds.Width.ShouldBeGreaterThan(320);
        toolTip.UseLayoutRounding.ShouldBeTrue();
        ToolTip.SetIsOpen(link, false);
        window.Close();
    });

    [Fact]
    public Task ToolTip_WhenThePointerStaysNearTheLink_KeepsOpen() => fixture.Dispatch(() =>
    {
        var (window, text) = Show("Before ", LongLink, " after");
        var link = text.Links.Single();
        var line = Lines(text, link)[1];
        bool IsOpenAfterMovingTo(Point point)
        {
            window.MouseMove(text.TranslatePoint(point, window)!.Value);
            return ToolTip.GetIsOpen(link);
        }
        ToolTip.SetShowDelay(link, 0);
        IsOpenAfterMovingTo(line.Center).ShouldBeTrue();
        window.UpdateLayout();
        var toolTip = (ToolTip)ToolTip.GetTip(link)!;
        var tip = new Rect(toolTip.TranslatePoint(default, text)!.Value, toolTip.Bounds.Size);

        IsOpenAfterMovingTo(new Point(line.Right + 8, line.Bottom - 2)).ShouldBeTrue();
        link.IsPointerOver.ShouldBeFalse();
        IsOpenAfterMovingTo(new Point(line.Center.X, (line.Bottom + tip.Top) / 2)).ShouldBeTrue();
        IsOpenAfterMovingTo(line.Center).ShouldBeTrue();
        IsOpenAfterMovingTo(new Point(line.Right + 8, line.Bottom - 2)).ShouldBeTrue();
        IsOpenAfterMovingTo(new Point(line.Center.X, text.Bounds.Bottom + 300)).ShouldBeFalse();
        IsOpenAfterMovingTo(line.Center).ShouldBeTrue();
        IsOpenAfterMovingTo(new Point(line.Center.X, -15)).ShouldBeFalse();
        ToolTip.GetServiceEnabled(window).ShouldBeTrue();
        window.Close();
    });

    [Fact]
    public Task ToolTip_AfterMovingFromAnotherLink_StaysOpenNearTheNewOne() => fixture.Dispatch(() =>
    {
        var (window, text) = Show("Before ", "link-one", " and ");
        AddLink(text, "link-two");
        window.UpdateLayout();
        var links = text.Links.ToList();
        var line = Lines(text, links[1]).ShouldHaveSingleItem();
        foreach (var link in links) ToolTip.SetShowDelay(link, 0);

        foreach (var point in new[] { Lines(text, links[0])[0].Center, new Point(line.X + 3, line.Bottom - 2), new Point(line.Center.X, line.Bottom + 2) })
        {
            window.MouseMove(text.TranslatePoint(point, window)!.Value);
            window.UpdateLayout();
        }

        links.Select(ToolTip.GetIsOpen).ShouldBe([false, true]);
        links[1].IsPointerOver.ShouldBeFalse();
        window.Close();
    });

    [Theory]
    [InlineData("tooltip")]
    [InlineData("text")]
    [InlineData("card")]
    [InlineData("view")]
    [InlineData("window")]
    public Task ToolTip_WhenItsLinkGoesAwayWithThePointerStill_LeavesTheWindowAsItWas(string gone) => fixture.Dispatch(() =>
    {
        var (window, text) = Show("Before ", LongLink, " after");
        var cards = new StackPanel();
        window.Content = null;
        cards.Children.Add(text);
        window.Content = new ScrollViewer { Content = cards };
        window.UpdateLayout();
        var link = OpenToolTip(window, text);
        var enabledWhileOpen = ToolTip.GetServiceEnabled(window);

        switch (gone)
        {
            case "tooltip": ToolTip.SetIsOpen(link, false); break;
            case "text": text.Reset(null); break;
            case "card": cards.Children.Clear(); break;
            case "view": window.Content = new Border(); break;
            case "window": window.Close(); break;
        }

        (enabledWhileOpen, ToolTip.GetIsOpen(link), ToolTip.GetServiceEnabled(window)).ShouldBe((false, false, true));
        ToolTip.SetServiceEnabled(window, false);
        window.RaiseEvent(Moved(window, new Point(590, 590)));
        ToolTip.GetServiceEnabled(window).ShouldBeFalse();
        window.Close();
    });

    [Theory]
    [InlineData("hidden")]
    [InlineData("disabled")]
    public Task ToolTip_WhenItsLinkIsHiddenOrDisabledWithThePointerStill_StaysOpenUntilAnotherOneTakesOver(string change) => fixture.Dispatch(() =>
    {
        var (window, text) = Show("Before ", LongLink, " after");
        window.Content = null;
        var cards = new StackPanel { Children = { text } };
        window.Content = cards;
        window.UpdateLayout();
        var link = OpenToolTip(window, text);
        var other = new Button { Content = "Other", Width = 300, Height = 200 };
        ToolTip.SetTip(other, "Other tooltip");
        ToolTip.SetShowDelay(other, 0);

        if (change == "hidden") text.IsVisible = false;
        else text.IsEnabled = false;
        RenderUntil(window, () => !link.IsPointerOver);
        var openAfterTheChange = ToolTip.GetIsOpen(link);
        cards.Children.Insert(0, other);
        RenderUntil(window, () => ToolTip.GetIsOpen(other));

        (openAfterTheChange, ToolTip.GetIsOpen(link), ToolTip.GetIsOpen(other)).ShouldBe((true, false, true));
        ToolTip.GetServiceEnabled(window).ShouldBeTrue();
        window.Close();
    });

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    public Task ToolTip_WhenTheApplicationIsDeactivated_Closes(int active) => fixture.Dispatch(() =>
    {
        var (window, text) = Show("Before ", LongLink, " after");
        var link = OpenToolTip(window, text);
        var handled = false;

        link.CloseToolTipWithApplication(0, 0x001C, active, 0, ref handled);

        (ToolTip.GetIsOpen(link), ToolTip.GetServiceEnabled(window), handled).ShouldBe((active == 1, active == 0, false));
        window.Close();
    });

    [Fact]
    public Task ToolTip_WhenItsLinkMovesAway_StaysOpenWhereTheLinkWas() => fixture.Dispatch(() =>
    {
        var (window, text) = Show("Before ", LongLink, " after");
        var link = text.Links.Single();
        var line = Lines(text, link)[1];
        OpenToolTip(window, text);
        var below = text.TranslatePoint(new Point(line.Right + 8, line.Bottom - 2), window)!.Value;

        text.Margin = new Thickness(20, 300, 0, 0);
        window.UpdateLayout();
        window.MouseMove(below);
        var openWhereItWas = ToolTip.GetIsOpen(link);
        window.MouseMove(new Point(below.X, 250));

        (openWhereItWas, ToolTip.GetIsOpen(link), ToolTip.GetServiceEnabled(window)).ShouldBe((true, false, true));
        window.Close();
    });

    [Fact]
    public Task Reset_WithALinkFocusedAndItsToolTipOpen_LeavesNothingBehind() => fixture.Dispatch(() =>
    {
        var (window, text) = Show("Before ", LongLink, " after");
        window.EnableKeyboardToolTips();
        var link = text.Links.Single();
        ToolTip.SetShowDelay(link, 0);
        Press(window, Key.Tab);
        ToolTip.SetIsOpen(link, true);

        text.Reset(null);
        window.UpdateLayout();

        Runs(text).ShouldBeEmpty();
        text.Links.ShouldBeEmpty();
        ToolTip.GetIsOpen(link).ShouldBeFalse();
        link.IsFocused.ShouldBeFalse();
        link.GetVisualParent().ShouldBeNull();
        window.Close();
    });

    private static (Window Window, LinkTextBlock Text) Show(string before, string link, string after, string? name = null)
    {
        TestData.SettingsViewModel();
        var text = new LinkTextBlock { UseLayoutRounding = false, Width = 260, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top, Margin = new Thickness(20) };
        text.Reset($"{before}{name ?? link}{after}");
        text.AddText([new Run(before)]);
        AddLink(text, link, name);
        text.AddText([new Run(after)]);
        var window = ThemedWindow.Create(text, AppTheme.Volcarona);
        window.Show();
        return (window, text);
    }

    private static TextLink OpenToolTip(Window window, LinkTextBlock text)
    {
        var link = text.Links.Single();
        ToolTip.SetShowDelay(link, 0);
        window.MouseMove(text.TranslatePoint(Lines(text, link)[1].Center, window)!.Value);
        window.UpdateLayout();
        ToolTip.GetIsOpen(link).ShouldBeTrue();
        return link;
    }

    private static PointerEventArgs Moved(Window window, Point point) =>
        new(InputElement.PointerMovedEvent, window, new Pointer(Pointer.GetNextFreeId(), PointerType.Mouse, true), window, point, 0, PointerPointProperties.None, KeyModifiers.None);

    private static void RenderUntil(Window window, Func<bool> done)
    {
        window.UpdateLayout();

        for (var i = 0; i < 200 && !done(); i++)
        {
            window.InvalidateVisual();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Thread.Sleep(5);
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static void AddLink(LinkTextBlock text, string link, string? name = null) => text.AddLink(new LinkTextParser.Segment(name ?? link, RefusedUrl), [new Run(link)]);

    private static List<Run> Runs(LinkTextBlock text) => [.. text.Children.OfType<TextBlock>().Single().Inlines!.Cast<Run>()];

    private static List<Rect> Lines(LinkTextBlock text, TextLink link) => [.. text.Children.OfType<TextBlock>().Single().TextLayout.HitTestTextRange(link.Start, link.Length)];

    private static int OpenedBy(Action action)
    {
        var entries = new List<string>();
        using var capture = Logs.Capture((_, message) => entries.Add(message));
        action();
        return entries.Count(entry => entry.Contains(RefusedUrl));
    }

    private static void Click(Window window, Point press, Point release, MouseButton button = MouseButton.Left)
    {
        window.MouseMove(press);
        window.MouseDown(press, button);
        window.MouseMove(release);
        window.MouseUp(release, button);
    }

    private static void Press(Window window, Key key)
    {
        window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
        window.KeyRelease(key, RawInputModifiers.None, PhysicalKey.None, null);
    }

    private static Avalonia.Media.Imaging.WriteableBitmap Capture(Window window) => window.CaptureRenderedFrame().ShouldNotBeNull();

    private static List<Point> Differences(Avalonia.Media.Imaging.WriteableBitmap before, Avalonia.Media.Imaging.WriteableBitmap after)
    {
        var (first, width) = Pixels(before);
        var (second, _) = Pixels(after);
        return [.. Enumerable.Range(0, first.Length).Where(i => first[i] != second[i]).Select(i => new Point(i % width + 0.5, i / width + 0.5))];
    }

    private static (int[] Pixels, int Width) Pixels(Avalonia.Media.Imaging.WriteableBitmap bitmap)
    {
        using var frame = bitmap.Lock();
        var width = frame.RowBytes / 4;
        var pixels = new int[width * frame.Size.Height];
        System.Runtime.InteropServices.Marshal.Copy(frame.Address, pixels, 0, pixels.Length);
        return (pixels, width);
    }
}
