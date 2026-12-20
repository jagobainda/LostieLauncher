using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;

namespace LostieLauncher.Views.Components;

public partial class FaqCardComponent : UserControl
{
    public FaqCardComponent() => InitializeComponent();

    public static readonly StyledProperty<string> QuestionProperty =
        AvaloniaProperty.Register<FaqCardComponent, string>(nameof(Question), string.Empty);

    public string Question
    {
        get => GetValue(QuestionProperty);
        set => SetValue(QuestionProperty, value);
    }

    public static readonly StyledProperty<string> AnswerProperty =
        AvaloniaProperty.Register<FaqCardComponent, string>(nameof(Answer), string.Empty);

    public string Answer
    {
        get => GetValue(AnswerProperty);
        set => SetValue(AnswerProperty, value);
    }

    public static readonly StyledProperty<string> HighlightProperty =
        AvaloniaProperty.Register<FaqCardComponent, string>(nameof(Highlight), string.Empty);

    public string Highlight
    {
        get => GetValue(HighlightProperty);
        set => SetValue(HighlightProperty, value);
    }

    public static readonly StyledProperty<bool> IsExpandedProperty =
        AvaloniaProperty.Register<FaqCardComponent, bool>(nameof(IsExpanded), defaultBindingMode: BindingMode.TwoWay);

    public bool IsExpanded
    {
        get => GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    private void Header_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Properties.PointerUpdateKind == PointerUpdateKind.LeftButtonPressed) IsExpanded = !IsExpanded;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == QuestionProperty || change.Property == AnswerProperty || change.Property == HighlightProperty) RenderTexts();
    }

    private void RenderTexts()
    {
        var term = Highlight?.Trim() ?? string.Empty;
        RenderQuestion(term);
        RenderAnswer(term);
    }

    private void RenderQuestion(string term)
    {
        QuestionText.Reset(Question);
        QuestionText.AddText(BuildHighlightedRuns(LineBreakHints.Add(Question), term));
    }

    private void RenderAnswer(string term)
    {
        AnswerText.Reset(Answer);

        foreach (var segment in LinkTextParser.Parse(Answer))
        {
            var runs = BuildHighlightedRuns(LineBreakHints.Add(segment.Text), term, segment.IsLink);
            if (segment.IsLink) AnswerText.AddLink(segment, runs);
            else AnswerText.AddText(runs);
        }
    }

    private static IEnumerable<Run> BuildHighlightedRuns(string text, string term, bool isLink = false)
    {
        if (string.IsNullOrEmpty(text)) yield break;

        var index = 0;

        foreach (var (start, length) in SearchMatcher.FindMatches(text, term))
        {
            if (start > index) yield return new Run(text[index..start]);

            var highlighted = new Run(text[start..(start + length)]) { FontWeight = FontWeight.Bold };
            if (!isLink)
            {
                highlighted.TextDecorations = TextDecorations.Underline;
                highlighted.Bind(TextElement.ForegroundProperty, highlighted.GetResourceObservable("PrimaryFgBrush"));
            }
            yield return highlighted;

            index = start + length;
        }

        if (index < text.Length) yield return new Run(text[index..]);
    }
}
