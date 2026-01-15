using PyMuPdf4LLM.Models;
using PyMuPdf4LLM.TextProcessing;

namespace PyMuPdf4LLM.Lists;

/// <summary>
/// Consolidates consecutive list blocks into structured lists.
/// </summary>
public static class ListConsolidator
{
    /// <summary>
    /// Vertical gap threshold multiplier for list item grouping.
    /// </summary>
    public const float VerticalGapThresholdMultiplier = 2.5f;

    /// <summary>
    /// Minimum vertical gap threshold in points.
    /// </summary>
    public const float MinVerticalGapThreshold = 20.0f;

    /// <summary>
    /// Maximum indentation level.
    /// </summary>
    public const int MaxIndentLevel = 6;

    /// <summary>
    /// Cleans a list item text by removing the bullet/number marker.
    /// </summary>
    public static (string CleanedText, ListType Type, string? Prefix) CleanListItemText(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return (string.Empty, ListType.Bulleted, null);

        string trimmed = text.TrimStart();
        if (trimmed.Length == 0)
            return (string.Empty, ListType.Bulleted, null);

        ListType type = ListType.Bulleted;
        string? prefix = null;
        int startIndex = 0;

        // Check for numbered list prefix
        var (foundNumber, numberPrefix) = TextAnalyzer.ExtractNumberedPrefix(trimmed);
        if (foundNumber && numberPrefix != null)
        {
            type = ListType.Numbered;
            prefix = numberPrefix;
            startIndex = numberPrefix.Length;

            // Skip whitespace after prefix
            while (startIndex < trimmed.Length && char.IsWhiteSpace(trimmed[startIndex]))
                startIndex++;
        }
        else
        {
            // Check for bullet character
            int idx = 0;
            int rune = UnicodeHelper.GetRune(trimmed, ref idx);
            int normalized = UnicodeHelper.NormalizePrivateListUnicode(rune);

            if (UnicodeHelper.IsBulletRune(normalized))
            {
                // Check if followed by whitespace
                if (idx >= trimmed.Length || char.IsWhiteSpace(trimmed[idx]))
                {
                    type = ListType.Bulleted;
                    startIndex = idx;

                    // Skip whitespace after bullet
                    while (startIndex < trimmed.Length && char.IsWhiteSpace(trimmed[startIndex]))
                        startIndex++;
                }
            }
        }

        // Extract remaining text, replacing internal newlines with spaces
        string remaining = trimmed.Substring(startIndex);
        string cleaned = NormalizeListItemText(remaining);

        return (cleaned, type, prefix);
    }

    /// <summary>
    /// Normalizes list item text by collapsing whitespace and trimming.
    /// </summary>
    private static string NormalizeListItemText(string text)
    {
        var result = new System.Text.StringBuilder(text.Length);
        bool lastWasSpace = true;

        foreach (char c in text)
        {
            if (c == '\n' || c == '\r' || c == '\t')
            {
                if (!lastWasSpace && result.Length > 0)
                {
                    result.Append(' ');
                    lastWasSpace = true;
                }
            }
            else if (c == ' ')
            {
                if (!lastWasSpace && result.Length > 0)
                {
                    result.Append(' ');
                    lastWasSpace = true;
                }
            }
            else
            {
                result.Append(c);
                lastWasSpace = false;
            }
        }

        // Trim trailing space
        while (result.Length > 0 && result[result.Length - 1] == ' ')
            result.Length--;

        return result.ToString();
    }

    /// <summary>
    /// Calculates indentation level based on x-position offset.
    /// </summary>
    public static int CalculateIndentLevel(float xPosition, float baseX, float fontSize)
    {
        float xOffset = xPosition - baseX;
        float indentUnit = fontSize * 2;
        if (indentUnit < 8)
            indentUnit = 16; // Default indent unit

        int level = (int)(xOffset / indentUnit);
        return Math.Clamp(level, 0, MaxIndentLevel);
    }

    /// <summary>
    /// Determines if two consecutive list blocks should be merged.
    /// </summary>
    public static bool ShouldMergeListBlocks(BBox current, BBox next, float fontSize)
    {
        float verticalGap = next.Y0 - current.Y1;
        float threshold = Math.Max(fontSize * VerticalGapThresholdMultiplier, MinVerticalGapThreshold);

        return verticalGap <= threshold;
    }

    /// <summary>
    /// Splits a multi-line block text into individual list items.
    /// </summary>
    public static List<string> SplitIntoItems(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return new List<string>();

        return text
            .Split('\n')
            .Select(line => line.Trim())
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToList();
    }
}
