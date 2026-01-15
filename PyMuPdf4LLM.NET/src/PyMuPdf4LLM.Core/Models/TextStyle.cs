namespace PyMuPdf4LLM.Models;

/// <summary>
/// Text styling flags for a span.
/// </summary>
public readonly struct TextStyle : IEquatable<TextStyle>
{
    /// <summary>Text is bold.</summary>
    public bool Bold { get; init; }

    /// <summary>Text is italic.</summary>
    public bool Italic { get; init; }

    /// <summary>Text is monospace/code.</summary>
    public bool Monospace { get; init; }

    /// <summary>Text is struck out.</summary>
    public bool Strikeout { get; init; }

    /// <summary>Text is superscript.</summary>
    public bool Superscript { get; init; }

    /// <summary>Text is subscript.</summary>
    public bool Subscript { get; init; }

    /// <summary>
    /// Creates a new TextStyle with all default (false) values.
    /// </summary>
    public TextStyle() { }

    /// <summary>
    /// A default style with no flags set.
    /// </summary>
    public static readonly TextStyle Default = new();

    public bool Equals(TextStyle other)
    {
        return Bold == other.Bold &&
               Italic == other.Italic &&
               Monospace == other.Monospace &&
               Strikeout == other.Strikeout &&
               Superscript == other.Superscript &&
               Subscript == other.Subscript;
    }

    public override bool Equals(object? obj)
    {
        return obj is TextStyle other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Bold, Italic, Monospace, Strikeout, Superscript, Subscript);
    }

    public static bool operator ==(TextStyle left, TextStyle right) => left.Equals(right);
    public static bool operator !=(TextStyle left, TextStyle right) => !left.Equals(right);

    public override string ToString()
    {
        var flags = new List<string>();
        if (Bold) flags.Add("bold");
        if (Italic) flags.Add("italic");
        if (Monospace) flags.Add("mono");
        if (Strikeout) flags.Add("strike");
        if (Superscript) flags.Add("super");
        if (Subscript) flags.Add("sub");
        return flags.Count > 0 ? string.Join(",", flags) : "normal";
    }
}
