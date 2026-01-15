namespace PyMuPdf4LLM.Models;

/// <summary>
/// Content block classification types.
/// </summary>
public enum BlockType
{
    /// <summary>Regular paragraph text.</summary>
    Paragraph,

    /// <summary>Heading/title text.</summary>
    Heading,

    /// <summary>Table structure.</summary>
    Table,

    /// <summary>List (bulleted or numbered).</summary>
    List,

    /// <summary>Hyperlink.</summary>
    Link,

    /// <summary>Figure/image.</summary>
    Figure,

    /// <summary>Code block (monospace content).</summary>
    Code,

    /// <summary>Footnote reference or content.</summary>
    Footnote,

    /// <summary>Other/unclassified content.</summary>
    Other
}

/// <summary>
/// Extension methods for BlockType.
/// </summary>
public static class BlockTypeExtensions
{
    /// <summary>
    /// Converts a BlockType to its JSON string representation.
    /// </summary>
    public static string ToJsonString(this BlockType type) => type switch
    {
        BlockType.Paragraph => "text",
        BlockType.Heading => "heading",
        BlockType.Table => "table",
        BlockType.List => "list",
        BlockType.Link => "link",
        BlockType.Figure => "figure",
        BlockType.Code => "code",
        BlockType.Footnote => "footnote",
        BlockType.Other => "other",
        _ => "other"
    };

    /// <summary>
    /// Parses a JSON string to a BlockType.
    /// </summary>
    public static BlockType ParseBlockType(string value) => value switch
    {
        "text" => BlockType.Paragraph,
        "heading" => BlockType.Heading,
        "table" => BlockType.Table,
        "list" => BlockType.List,
        "link" => BlockType.Link,
        "figure" => BlockType.Figure,
        "code" => BlockType.Code,
        "footnote" => BlockType.Footnote,
        _ => BlockType.Other
    };
}
