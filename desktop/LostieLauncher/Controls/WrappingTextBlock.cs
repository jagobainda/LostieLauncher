using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace LostieLauncher.Controls;

public sealed class WrappingTextBlock : TextBlock
{
    private const double AdvanceUnitsPerPixel = 300;
    private const double SimulatedBoldExtraAdvance = 0.02;

    static WrappingTextBlock() => LineHeightProperty.OverrideMetadata<WrappingTextBlock>(new StyledPropertyMetadata<double>(double.NaN, coerce: (block, height) => double.IsNaN(height) ? ((WrappingTextBlock)block).GetFontLineHeight() : height));

    public WrappingTextBlock() => CoerceValue(LineHeightProperty);

    protected override Size MeasureOverride(Size availableSize)
    {
        var size = base.MeasureOverride(availableSize);
        return size.WithWidth(Math.Min(size.Width, TextLayout.Width));
    }

    protected override TextLayout CreateTextLayout(string? text)
    {
        var marked = LineBreakHints.Add(text);

        using (var layout = base.CreateTextLayout(marked))
        {
            foreach (var run in layout.TextLines.SelectMany(line => line.TextRuns).OfType<ShapedTextRun>()) RoundAdvances(run);
        }

        return base.CreateTextLayout(marked);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == FontSizeProperty || change.Property == FontFamilyProperty) CoerceValue(LineHeightProperty);
    }

    private double GetFontLineHeight() =>
        FontManager.Current.TryGetGlyphTypeface(new Typeface(FontFamily), out var font) ? new TextMetrics(font, FontSize).LineHeight : double.NaN;

    private static void RoundAdvances(ShapedTextRun run)
    {
        var glyphs = run.ShapedBuffer;

        for (var i = 0; i < glyphs.Length; i++)
        {
            var advance = Math.Round(GetAdvance(glyphs, glyphs[i]) * AdvanceUnitsPerPixel) / AdvanceUnitsPerPixel;
            glyphs[i] = new GlyphInfo(glyphs[i].GlyphIndex, glyphs[i].GlyphCluster, advance, glyphs[i].GlyphOffset);
        }

        run.GlyphRun.GlyphInfos = glyphs;
    }

    private static double GetAdvance(ShapedBuffer glyphs, GlyphInfo glyph)
    {
        var font = glyphs.GlyphTypeface;
        if (glyph.GlyphAdvance == 0 || !font.FontSimulations.HasFlag(FontSimulations.Bold) || !font.TryGetHorizontalGlyphAdvance(glyph.GlyphIndex, out var designAdvance)) return glyph.GlyphAdvance;

        return glyphs.FontRenderingEmSize * ((double)designAdvance / font.Metrics.DesignEmHeight + SimulatedBoldExtraAdvance);
    }
}
