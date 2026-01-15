namespace PyMuPdf4LLM.Models;

/// <summary>
/// A single cell in a table.
/// </summary>
public sealed class TableCell
{
    /// <summary>Cell bounding box.</summary>
    public BBox BBox { get; }

    /// <summary>Styled text spans for cell content.</summary>
    public IReadOnlyList<TextSpan> Spans { get; }

    /// <summary>
    /// Creates a new table cell.
    /// </summary>
    public TableCell(BBox bbox, IReadOnlyList<TextSpan> spans)
    {
        BBox = bbox;
        Spans = spans ?? throw new ArgumentNullException(nameof(spans));
    }

    /// <summary>
    /// Gets the plain text content of this cell.
    /// </summary>
    public string Text => string.Join("", Spans.Select(s => s.Text));

    /// <summary>
    /// Creates a simple cell with a single span.
    /// </summary>
    public static TableCell Simple(string text, float fontSize, BBox bbox)
    {
        var span = new TextSpan(text, fontSize, TextStyle.Default, bbox);
        return new TableCell(bbox, new[] { span });
    }

    /// <summary>
    /// Returns true if this cell has visible content.
    /// </summary>
    public bool HasVisibleContent()
    {
        if (BBox.IsEmpty) return false;
        var text = Text.Trim();
        return !string.IsNullOrWhiteSpace(text) && text.Any(c => !char.IsWhiteSpace(c) && c != '\u00A0');
    }

    public override string ToString() => $"Cell(\"{Text}\")";
}
