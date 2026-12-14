using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using AncAd.Latex2Cad;
using XamlMath;
using XamlMath.Boxes;
using XamlMath.Colors;
using XamlMath.Exceptions;
using XamlMath.Fonts;
using XamlMath.Rendering;
using XamlMath.Rendering.Transformations;

var brushes = new TestBrushFactory();
var predefined = new Dictionary<string, Func<SourceSpan, TexFormula>>();
new TexPredefinedFormulaParser(brushes).Parse(predefined);
var parser = new TexFormulaParser(brushes, predefined);
var font = new DefaultTexFont(new TestFontProvider(), 20);
var environment = new TexEnvironment(TexStyle.Display, font, font);

var sample = Render(@"\sigma = \frac{M_x}{W_x} + \sqrt{\alpha^2 + \beta^2}");
Check(sample.Text.Select(item => item.Text).SequenceEqual(
    new[] { "σ", "=", "M", "x", "W", "x", "+", "√", "α", "2", "+", "β", "2" }), "example Unicode glyphs");
Check(sample.Lines.Count == 2, "one fraction rule and one radical rule");
Check(sample.Lines.All(line => line.Start.Y == line.End.Y && line.Start.X < line.End.X),
    "horizontal rules extend from left to right");
var barY = sample.Lines[0].Start.Y;
Check(sample.Glyph("M").Baseline.Y > barY && sample.Glyph("W").Baseline.Y < barY, "inverted fraction Y axis");
Check(sample.Glyph("x").Height < sample.Glyph("M").Height &&
    sample.Glyph("x").Baseline.Y < sample.Glyph("M").Baseline.Y, "subscript height and baseline");
Check(sample.Glyph("2").Height < sample.Glyph("α").Height &&
    sample.Glyph("2").Baseline.Y > sample.Glyph("α").Baseline.Y, "superscript height and baseline");
Check(Close(sample.Glyph("σ").Height, 3.5), "base height");
Check(sample.Glyph("√").FitToBox && sample.Glyph("√").Descent > sample.Glyph("√").Ascent,
    "radical uses the extension font's vertical metrics");
Check(Close(sample.Glyph("√").Baseline.X + sample.Glyph("√").BoxWidth, sample.Lines[1].Start.X),
    "radical meets its overbar");

var scaled = Render(@"\sigma = \frac{M_x}{W_x} + \sqrt{\alpha^2 + \beta^2}", 7.0);
Check(Close(scaled.Glyph("β").Baseline.X, sample.Glyph("β").Baseline.X * 2) &&
    Close(scaled.Lines[0].Start.Y, sample.Lines[0].Start.Y * 2), "model coordinates scale with base height");

var operators = Render(@"\sum_{k=1}^{n}k + \int_0^1 x + \infty \leq \Omega \neq \mu");
Check(new[] { "∑", "∫", "∞", "≤", "Ω", "μ" }
    .All(symbol => operators.Text.Any(item => item.Text == symbol)), "operator variants and extended Unicode");
Check(operators.Glyph("∫").FitToBox, "integral uses the extent of its display glyph");
Check(Render(@"\phi\varphi").Text.Select(item => item.Text).SequenceEqual(new[] { "ϕ", "φ" }),
    "straight and curly phi remain distinct");
Check(Render(@"\overline{x}+\underline{y}+\cancel{z}").Lines.Count == 3, "other rules and diagonal stroke");
var transformed = new RecordingRenderer(3.5);
var testBox = new GlyphBox(font.GetDefaultCharInfo('x', TexStyle.Display).Value);
transformed.RenderTransformed(testBox, new Transformation[] { new Transformation.Translate(2, 1),
    new Transformation.Rotate(90) }, 1, 0);
transformed.RenderElement(testBox, 1, 1);
Check(Close(transformed.Text[0].Rotation, -Math.PI / 2) &&
    Close(transformed.Text[0].Baseline.X, 2 * transformed.Text[1].Baseline.X) &&
    Close(transformed.Text[0].Baseline.Y, 2 * transformed.Text[1].Baseline.Y) &&
    Close(transformed.Text[1].Rotation, 0), "nested transformations and restoration");
Check(Render(@"\left(\frac{\frac{\frac{a}{b}}{c}}{d}\right)").Text.Any(
    item => item.FitToBox && item.Text is "(" or "⎛"), "sized delimiters");
Check(Render(@"\mathcal{AB}").Text.Select(item => item.Text).SequenceEqual(new[] { "𝒜", "ℬ" }),
    "one glyph per calligraphic letter");

using var fontMetrics = typeof(TexFormula).Assembly.GetManifestResourceStream("XamlMath.Data.DefaultTexFont.xml");
var metricsXml = XDocument.Load(fontMetrics);
foreach (var entry in metricsXml.Descendants("SymbolMapping"))
{
    var glyph = font.GetCharInfo((string)entry.Attribute("name"), TexStyle.Display).Value;
    CheckGlyph(glyph);
}
foreach (var entry in metricsXml.Descendants("Font"))
{
    var id = (int)entry.Attribute("id");
    foreach (var next in entry.Descendants("NextLarger"))
        CheckGlyph(font.GetCharInfo(new CharFont((char)(int)next.Attribute("code"), (int)next.Attribute("fontId")),
            TexStyle.Display).Value);

    foreach (var slot in entry.Descendants("Extension").SelectMany(item => item.Attributes()))
        CheckGlyph(font.GetCharInfo(new CharFont((char)(int)slot, id), TexStyle.Display).Value);
}

foreach (var invalid in new[] { @"\frac{x}{", @"\sqrt[2", @"\unrecognized{x}", @"x}", @"\left(x" })
    CheckInvalid<TexParseException>(() => parser.Parse(invalid), invalid);
CheckInvalid<FormatException>(() => FormulaInput.CheckSize(new string('{', 65)), "deep grouping");
CheckInvalid<FormatException>(() => FormulaInput.CheckSize(string.Concat(Enumerable.Repeat(@"\left(", 65))), "nested delimiters");
FormulaInput.CheckSize(string.Concat(Enumerable.Repeat(@"\left(x\right)", 70)));
CheckInvalid<FormatException>(() => FormulaInput.CheckSize(new string('x', 4097)), "long input");

var originalCulture = CultureInfo.CurrentCulture;
try
{
    CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");
    Check(FormulaInput.TryParseHeight("3,5", out var height) && height == 3.5, "localized height");
    foreach (var badHeight in new[] { "0", "-2", "NaN", "1e1000", "text" })
        Check(!FormulaInput.TryParseHeight(badHeight, out _), "invalid height " + badHeight);
}
finally
{
    CultureInfo.CurrentCulture = originalCulture;
}

Console.WriteLine("LaTeX layout and input checks passed.");

RecordingRenderer Render(string source, double height = 3.5)
{
    var renderer = new RecordingRenderer(height);
    parser.Parse(source).RenderTo(renderer, environment, 0, 0);
    return renderer;
}

static bool Close(double a, double b) => Math.Abs(a - b) < 1e-8;

static void Check(bool success, string description)
{
    if (!success)
        throw new InvalidOperationException(description);
}

static void CheckGlyph(CharInfo glyph)
{
    var text = TexGlyphs.ToUnicode(glyph);
    Check(new StringInfo(text).LengthInTextElements == 1, $"font {glyph.FontId}, slot {(int)glyph.Character}");
}

static void CheckInvalid<T>(Action parse, string description) where T : Exception
{
    try
    {
        parse();
    }
    catch (T)
    {
        return;
    }

    throw new InvalidOperationException("Accepted invalid input " + description);
}

sealed class TestFontProvider : IFontProvider
{
    public IFontTypeface ReadFontFile(string fileName) => new TestTypeface();
    private sealed class TestTypeface : IFontTypeface { }
}

sealed class TestBrushFactory : IBrushFactory
{
    public IBrush FromColor(RgbaColor color) => new TestBrush();
    private sealed class TestBrush : IBrush { }
}

sealed class GlyphBox(CharInfo glyph) : Box
{
    public override void RenderTo(IElementRenderer renderer, double x, double y) =>
        renderer.RenderCharacter(glyph, x, y, null);

    public override int GetLastFontId() => glyph.FontId;
}

sealed class RecordingRenderer(double baseHeight) : FormulaRenderer(baseHeight)
{
    public List<GlyphPlacement> Text { get; } = new();
    public List<(Point Start, Point End)> Lines { get; } = new();

    public GlyphPlacement Glyph(string text) => Text.First(item => item.Text == text);

    protected override void DrawText(string text, Point baseline, double rotation, double height, bool fitToBox,
        double boxWidth, double ascent, double descent, IBrush foreground) =>
        Text.Add(new GlyphPlacement(text, baseline, rotation, height, fitToBox, boxWidth, ascent, descent));

    protected override void DrawLine(Point start, Point end, IBrush foreground) => Lines.Add((start, end));

    public record GlyphPlacement(string Text, Point Baseline, double Rotation, double Height, bool FitToBox,
        double BoxWidth, double Ascent, double Descent);
}
