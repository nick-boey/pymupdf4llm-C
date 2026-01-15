using System.Text.RegularExpressions;

namespace PyMuPdf4LLM.TextProcessing;

/// <summary>
/// Text analysis utilities for pattern detection.
/// </summary>
public static class TextAnalyzer
{
    private static readonly string[] HeadingKeywords =
    {
        "appendix", "chapter", "section", "heading", "article", "part"
    };

    private static readonly Regex NumericHeadingPattern = new(
        @"^\s*\d+[\.\)\:\-]+\s",
        RegexOptions.Compiled);

    private static readonly Regex NumberedListPattern = new(
        @"^\s*(?:\d+[\.\)]|[a-zA-Z][\.\)]|[ivxIVX]+[\.\)])\s",
        RegexOptions.Compiled);

    /// <summary>
    /// Returns true if text ends with sentence-ending punctuation.
    /// </summary>
    public static bool EndsWithPunctuation(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        // Trim trailing whitespace
        int len = text.Length;
        while (len > 0 && char.IsWhiteSpace(text[len - 1]))
            len--;

        if (len == 0)
            return false;

        char c = text[len - 1];
        return c == '.' || c == ':' || c == ';' || c == '?' || c == '!';
    }

    /// <summary>
    /// Returns true if text is all uppercase letters.
    /// </summary>
    public static bool IsAllCaps(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        bool hasAlpha = false;
        foreach (char c in text)
        {
            if (char.IsLetter(c))
            {
                hasAlpha = true;
                if (!char.IsUpper(c))
                    return false;
            }
        }
        return hasAlpha;
    }

    /// <summary>
    /// Returns true if text starts with a heading keyword (chapter, section, etc.).
    /// </summary>
    public static bool StartsWithHeadingKeyword(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        string trimmed = text.TrimStart();

        foreach (string keyword in HeadingKeywords)
        {
            if (trimmed.Length >= keyword.Length &&
                trimmed.AsSpan(0, keyword.Length).Equals(keyword.AsSpan(), StringComparison.OrdinalIgnoreCase))
            {
                // Check delimiter after keyword
                if (trimmed.Length == keyword.Length)
                    return true;

                char next = trimmed[keyword.Length];
                if (char.IsWhiteSpace(next) || next == ':' || next == '-')
                    return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Returns true if text starts with a numeric heading pattern (1., 1.2, etc.).
    /// </summary>
    public static bool StartsWithNumericHeading(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        string trimmed = text.TrimStart();
        if (trimmed.Length == 0)
            return false;

        int index = 0;
        bool seenDigit = false;
        bool seenSeparator = false;

        while (index < trimmed.Length)
        {
            char c = trimmed[index];

            if (char.IsDigit(c))
            {
                seenDigit = true;
                index++;
                continue;
            }

            if (c == '.' || c == ')' || c == ':' || c == '-')
            {
                seenSeparator = true;
                index++;
                continue;
            }

            break;
        }

        if (!seenDigit || !seenSeparator)
            return false;

        // Must not end with the pattern - there needs to be more text
        if (index >= trimmed.Length)
            return false;

        // Next char must be whitespace or hyphen/paren
        char nextChar = trimmed[index];
        return char.IsWhiteSpace(nextChar) || nextChar == '-' || nextChar == ')';
    }

    /// <summary>
    /// Returns true if text starts with a bullet character.
    /// </summary>
    public static bool StartsWithBullet(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        string trimmed = text.TrimStart();
        if (trimmed.Length == 0)
            return false;

        int index = 0;
        int rune = UnicodeHelper.GetRune(trimmed, ref index);

        // Check for bullet character
        if (UnicodeHelper.IsBulletRune(rune))
        {
            // Bullet must be followed by space or end of string
            if (index >= trimmed.Length)
                return true;
            char next = trimmed[index];
            if (next == ' ' || next == '\t' || next == '\n')
                return true;
        }

        // Check for numbered list: (1), 1., a., i., etc.
        return StartsWithNumberedListMarker(trimmed);
    }

    /// <summary>
    /// Returns true if text starts with a numbered list marker.
    /// </summary>
    public static bool StartsWithNumberedListMarker(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        string trimmed = text.TrimStart();
        int index = 0;

        // Handle optional opening paren
        if (index < trimmed.Length && trimmed[index] == '(')
            index++;

        // Check for digit-based number
        if (index < trimmed.Length && char.IsDigit(trimmed[index]))
        {
            while (index < trimmed.Length && char.IsDigit(trimmed[index]))
                index++;

            if (index < trimmed.Length && (trimmed[index] == '.' || trimmed[index] == ')'))
            {
                index++;
                if (index >= trimmed.Length || trimmed[index] == ' ' || trimmed[index] == '\t' || trimmed[index] == '\n')
                    return true;
            }
            return false;
        }

        // Check for single letter marker (a., A., etc.)
        if (index < trimmed.Length && char.IsLetter(trimmed[index]) &&
            index + 1 < trimmed.Length && (trimmed[index + 1] == '.' || trimmed[index + 1] == ')'))
        {
            index += 2;
            if (index >= trimmed.Length || trimmed[index] == ' ' || trimmed[index] == '\t' || trimmed[index] == '\n')
                return true;
        }

        // Check for roman numerals (i., ii., I., II., etc.)
        int romanStart = index;
        while (index < trimmed.Length)
        {
            char c = char.ToLowerInvariant(trimmed[index]);
            if (c == 'i' || c == 'v' || c == 'x')
                index++;
            else
                break;
        }

        if (index > romanStart && index < trimmed.Length && (trimmed[index] == '.' || trimmed[index] == ')'))
        {
            index++;
            if (index >= trimmed.Length || trimmed[index] == ' ' || trimmed[index] == '\t' || trimmed[index] == '\n')
                return true;
        }

        return false;
    }

    /// <summary>
    /// Extracts a numbered list prefix from text if present.
    /// </summary>
    public static (bool Found, string? Prefix) ExtractNumberedPrefix(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return (false, null);

        string trimmed = text.TrimStart();
        int index = 0;
        int start = 0;

        // Check for digit-based number
        if (index < trimmed.Length && char.IsDigit(trimmed[index]))
        {
            while (index < trimmed.Length && char.IsDigit(trimmed[index]))
                index++;

            if (index < trimmed.Length && (trimmed[index] == '.' || trimmed[index] == ')'))
            {
                index++;
                if (index >= trimmed.Length || trimmed[index] == ' ' || trimmed[index] == '\t')
                    return (true, trimmed[start..index]);
            }
            return (false, null);
        }

        // Check for single letter marker
        if (index < trimmed.Length && char.IsLetter(trimmed[index]) &&
            index + 1 < trimmed.Length && (trimmed[index + 1] == '.' || trimmed[index + 1] == ')'))
        {
            if (index + 2 >= trimmed.Length || trimmed[index + 2] == ' ' || trimmed[index + 2] == '\t')
                return (true, trimmed[start..(index + 2)]);
        }

        // Check for roman numerals
        int romanStart = index;
        while (index < trimmed.Length)
        {
            char c = char.ToLowerInvariant(trimmed[index]);
            if (c == 'i' || c == 'v' || c == 'x')
                index++;
            else
                break;
        }

        if (index > romanStart && index < trimmed.Length && (trimmed[index] == '.' || trimmed[index] == ')'))
        {
            index++;
            if (index >= trimmed.Length || trimmed[index] == ' ' || trimmed[index] == '\t')
                return (true, trimmed[start..index]);
        }

        return (false, null);
    }

    /// <summary>
    /// Returns true if text appears to be a lone page number.
    /// </summary>
    public static bool IsLonePageNumber(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        string trimmed = text.Trim();
        if (trimmed.Length == 0 || trimmed.Length > 4)
            return false;

        foreach (char c in trimmed)
        {
            if (!char.IsDigit(c))
                return false;
        }

        return true;
    }
}
