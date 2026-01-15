namespace PyMuPdf4LLM.Models;

/// <summary>
/// A single item in a list block.
/// </summary>
public sealed class ListItem
{
    /// <summary>Styled text spans for the item content.</summary>
    public IReadOnlyList<TextSpan> Spans { get; }

    /// <summary>List type (bulleted or numbered).</summary>
    public ListType ListType { get; }

    /// <summary>Indentation level (0-6).</summary>
    public int Indent { get; }

    /// <summary>Original prefix (e.g., "1.", "a)", "-").</summary>
    public string? Prefix { get; }

    /// <summary>
    /// Creates a new list item.
    /// </summary>
    public ListItem(
        IReadOnlyList<TextSpan> spans,
        ListType listType,
        int indent,
        string? prefix = null)
    {
        Spans = spans ?? throw new ArgumentNullException(nameof(spans));
        ListType = listType;
        Indent = Math.Clamp(indent, 0, 6);
        Prefix = prefix;
    }

    /// <summary>
    /// Gets the plain text content of this item.
    /// </summary>
    public string Text => string.Join("", Spans.Select(s => s.Text));

    /// <summary>
    /// Creates a simple list item with a single span.
    /// </summary>
    public static ListItem Simple(string text, float fontSize, ListType type, int indent = 0, string? prefix = null)
    {
        var span = TextSpan.Simple(text, fontSize);
        return new ListItem(new[] { span }, type, indent, prefix);
    }

    public override string ToString() =>
        $"ListItem({ListType}, indent={Indent}, prefix=\"{Prefix ?? ""}\", \"{Text}\")";
}
