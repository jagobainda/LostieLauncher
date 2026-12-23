using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace LostieLauncher.Controls;

public sealed class LinkTextBlock : Panel
{
    private readonly WrappingTextBlock _text = new() { TextWrapping = TextWrapping.Wrap };

    public LinkTextBlock() => Children.Add(_text);

    internal string Text { get; private set; } = string.Empty;

    internal IEnumerable<TextLink> Links => Children.OfType<TextLink>();

    internal void Reset(string? text)
    {
        Text = text ?? string.Empty;
        _text.Inlines!.Clear();
        Children.RemoveAll(Links.ToList());
    }

    internal void AddText(IEnumerable<Run> runs) => _text.Inlines!.AddRange(runs);

    internal void AddLink(LinkTextParser.Segment segment, IEnumerable<Run> runs)
    {
        var inlines = runs.ToList();
        var link = new TextLink { Start = _text.Inlines!.Text?.Length ?? 0, Length = inlines.Sum(run => run.Text!.Length) };
        AutomationProperties.SetName(link, segment.Text);
        AutomationProperties.SetHelpText(link, segment.Url);
        ToolTip.SetTip(link, new ToolTip { Content = segment.Url });
        link.Click += (_, _) => UrlLauncher.OpenHttps(segment.Url);

        foreach (var run in inlines)
        {
            run.TextDecorations = TextDecorations.Underline;
            run.Bind(TextElement.ForegroundProperty, link.GetObservable(TextElement.ForegroundProperty));
        }

        AddText(inlines);
        Children.Add(link);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property.Inherits) InvalidateArrange();
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        _text.Arrange(new Rect(finalSize));
        foreach (var link in Links) link.ArrangeOver([.. _text.TextLayout.HitTestTextRange(link.Start, link.Length)]);
        return finalSize;
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new LinkTextBlockAutomationPeer(this);

    private sealed class LinkTextBlockAutomationPeer(LinkTextBlock owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;

        protected override string GetNameCore() => owner.Text;

        protected override IReadOnlyList<AutomationPeer> GetChildrenCore() => [.. owner.Links.Select(CreatePeerForElement)];
    }
}
