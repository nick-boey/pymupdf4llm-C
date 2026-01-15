namespace PyMuPdf4LLM.Models;

/// <summary>
/// A PDF content block with type, styling, and optional table/list data.
/// </summary>
public sealed class Block
{
    /// <summary>Block type classification.</summary>
    public BlockType Type { get; }

    /// <summary>Bounding box.</summary>
    public BBox BBox { get; }

    /// <summary>Unicode character count.</summary>
    public int Length { get; }

    /// <summary>Styled text spans.</summary>
    public IReadOnlyList<TextSpan> Spans { get; }

    /// <summary>Number of text lines (for paragraph/code).</summary>
    public int? Lines { get; }

    /// <summary>Heading level 1-6 (for heading type).</summary>
    public int? Level { get; }

    /// <summary>Table rows (for table type).</summary>
    public IReadOnlyList<TableRow>? Rows { get; }

    /// <summary>Row count (for table type).</summary>
    public int? RowCount { get; }

    /// <summary>Column count (for table type).</summary>
    public int? ColCount { get; }

    /// <summary>Cell count (for table type).</summary>
    public int? CellCount { get; }

    /// <summary>List items (for list type).</summary>
    public IReadOnlyList<ListItem>? Items { get; }

    /// <summary>
    /// Creates a new block.
    /// </summary>
    public Block(
        BlockType type,
        BBox bbox,
        int length,
        IReadOnlyList<TextSpan> spans,
        int? lines = null,
        int? level = null,
        IReadOnlyList<TableRow>? rows = null,
        int? rowCount = null,
        int? colCount = null,
        int? cellCount = null,
        IReadOnlyList<ListItem>? items = null)
    {
        Type = type;
        BBox = bbox;
        Length = length;
        Spans = spans ?? throw new ArgumentNullException(nameof(spans));
        Lines = lines;
        Level = level;
        Rows = rows;
        RowCount = rowCount;
        ColCount = colCount;
        CellCount = cellCount;
        Items = items;
    }

    /// <summary>
    /// Gets the plain text content of this block.
    /// </summary>
    public string Text => string.Join("", Spans.Select(s => s.Text));

    /// <summary>
    /// Returns true if this block has visible content.
    /// </summary>
    public bool HasVisibleContent()
    {
        if (Type == BlockType.Table)
            return Rows?.Any(r => r.HasVisibleContent()) ?? false;

        if (Type == BlockType.List)
            return Items?.Any(i => !string.IsNullOrWhiteSpace(i.Text)) ?? false;

        var text = Text.Trim();
        return !string.IsNullOrWhiteSpace(text) && text.Any(c => !char.IsWhiteSpace(c) && c != '\u00A0');
    }

    public override string ToString() => $"Block({Type}, {Length} chars, {Spans.Count} spans)";
}

/// <summary>
/// Builder for creating Block instances.
/// </summary>
public sealed class BlockBuilder
{
    public BlockType Type { get; set; } = BlockType.Paragraph;
    public BBox BBox { get; set; } = BBox.Empty;
    public int Length { get; set; }
    public List<TextSpan> Spans { get; } = new();
    public int? Lines { get; set; }
    public int? Level { get; set; }
    public List<TableRow>? Rows { get; set; }
    public int? RowCount { get; set; }
    public int? ColCount { get; set; }
    public int? CellCount { get; set; }
    public List<ListItem>? Items { get; set; }

    public Block Build() => new(
        Type, BBox, Length, Spans, Lines, Level,
        Rows, RowCount, ColCount, CellCount, Items);
}
