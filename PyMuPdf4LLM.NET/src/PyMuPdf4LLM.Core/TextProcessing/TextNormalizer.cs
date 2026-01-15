using System.Text;

namespace PyMuPdf4LLM.TextProcessing;

/// <summary>
/// Text normalization utilities for whitespace, newlines, and unicode.
/// </summary>
public static class TextNormalizer
{
    /// <summary>
    /// Normalizes text by collapsing whitespace and handling newlines.
    /// </summary>
    public static string Normalize(string? input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        var sb = new StringBuilder(input.Length);
        bool lastSpace = true;
        bool lastWasNewline = false;

        foreach (char c in input)
        {
            if (c == '\r')
                continue;

            if (c == '\n')
            {
                // Remove trailing space before newline
                if (sb.Length > 0 && sb[sb.Length - 1] == ' ')
                    sb.Length--;

                if (!lastWasNewline)
                    sb.Append('\n');

                lastSpace = true;
                lastWasNewline = true;
                continue;
            }

            lastWasNewline = false;

            // Convert tabs/formfeed/vtab to space
            char normalized = c;
            if (c == '\t' || c == '\f' || c == '\v')
                normalized = ' ';

            if (char.IsWhiteSpace(normalized))
            {
                if (!lastSpace && sb.Length > 0)
                {
                    sb.Append(' ');
                    lastSpace = true;
                }
                continue;
            }

            sb.Append(normalized);
            lastSpace = false;
        }

        // Trim trailing whitespace and newlines
        while (sb.Length > 0 && (sb[sb.Length - 1] == ' ' || sb[sb.Length - 1] == '\n'))
            sb.Length--;

        return sb.ToString();
    }

    /// <summary>
    /// Trims leading and trailing whitespace from text.
    /// </summary>
    public static string TrimWhitespace(string? text)
    {
        return text?.Trim() ?? string.Empty;
    }

    /// <summary>
    /// Returns true if the text has visible (printable) content.
    /// </summary>
    public static bool HasVisibleContent(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        foreach (char c in text)
        {
            // Check for visible ASCII characters (33-126)
            if (c >= 33 && c <= 126)
                return true;
        }
        return false;
    }

    /// <summary>
    /// Counts the number of Unicode scalar values (code points) in a string.
    /// </summary>
    public static int CountUnicodeChars(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        int count = 0;
        for (int i = 0; i < text.Length; i++)
        {
            // Count code points, not UTF-16 code units
            if (!char.IsLowSurrogate(text[i]))
                count++;
        }
        return count;
    }
}
