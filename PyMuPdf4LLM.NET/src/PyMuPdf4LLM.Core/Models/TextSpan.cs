namespace PyMuPdf4LLM.Models;

/// <summary>
/// A styled text span within a block.
/// </summary>
public sealed class TextSpan
{
    /// <summary>UTF-8 text content.</summary>
    public string Text { get; }

    /// <summary>Font size in points.</summary>
    public float FontSize { get; }

    /// <summary>Text styling flags.</summary>
    public TextStyle Style { get; }

    /// <summary>Bounding box.</summary>
    public BBox BBox { get; }

    /// <summary>Whether this span is a hyperlink.</summary>
    public bool IsLink { get; }

    /// <summary>URI target if this is a link.</summary>
    public string? Uri { get; }

    /// <summary>
    /// Creates a new text span.
    /// </summary>
    public TextSpan(
        string text,
        float fontSize,
        TextStyle style,
        BBox bbox,
        bool isLink = false,
        string? uri = null)
    {
        Text = text ?? throw new ArgumentNullException(nameof(text));
        FontSize = fontSize;
        Style = style;
        BBox = bbox;
        IsLink = isLink;
        Uri = uri;
    }

    /// <summary>
    /// Creates a simple text span with default style.
    /// </summary>
    public static TextSpan Simple(string text, float fontSize) =>
        new(text, fontSize, TextStyle.Default, BBox.Empty);

    public override string ToString() => $"Span(\"{Text}\", {FontSize:F1}pt, {Style})";
}
