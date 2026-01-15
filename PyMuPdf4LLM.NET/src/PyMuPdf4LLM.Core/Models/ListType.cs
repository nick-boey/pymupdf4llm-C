namespace PyMuPdf4LLM.Models;

/// <summary>
/// Type of list item.
/// </summary>
public enum ListType
{
    /// <summary>Bulleted list item.</summary>
    Bulleted,

    /// <summary>Numbered list item.</summary>
    Numbered
}

/// <summary>
/// Extension methods for ListType.
/// </summary>
public static class ListTypeExtensions
{
    /// <summary>
    /// Converts a ListType to its JSON string representation.
    /// </summary>
    public static string ToJsonString(this ListType type) => type switch
    {
        ListType.Bulleted => "bulleted",
        ListType.Numbered => "numbered",
        _ => "bulleted"
    };

    /// <summary>
    /// Parses a JSON string to a ListType.
    /// </summary>
    public static ListType ParseListType(string value) => value switch
    {
        "numbered" => ListType.Numbered,
        _ => ListType.Bulleted
    };
}
