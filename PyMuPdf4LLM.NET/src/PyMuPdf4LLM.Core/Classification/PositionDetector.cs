using PyMuPdf4LLM.Models;

namespace PyMuPdf4LLM.Classification;

/// <summary>
/// Position-based style detection (superscript, subscript, margin content).
/// </summary>
public static class PositionDetector
{
    /// <summary>
    /// Threshold multiplier for superscript/subscript detection.
    /// </summary>
    public const float PositionThresholdMultiplier = 0.3f;

    /// <summary>
    /// Default margin threshold as percentage of page height.
    /// </summary>
    public const float DefaultMarginThreshold = 0.08f;

    /// <summary>
    /// Detects if a character is superscript based on position.
    /// </summary>
    public static bool IsSuperscriptPosition(float charY0, float lineY0, float charSize)
    {
        float threshold = charSize * PositionThresholdMultiplier;
        return charY0 < lineY0 - threshold;
    }

    /// <summary>
    /// Detects if a character is subscript based on position.
    /// </summary>
    public static bool IsSubscriptPosition(float charY1, float lineY1, float charSize)
    {
        float threshold = charSize * PositionThresholdMultiplier;
        return charY1 > lineY1 + threshold;
    }

    /// <summary>
    /// Detects if a digit is a footnote reference (small superscript digit after text).
    /// </summary>
    public static bool IsFootnoteReference(
        int rune,
        float charSize,
        float prevCharSize,
        int prevRune,
        bool prevWasFootnote)
    {
        // Must be a digit
        if (rune < '0' || rune > '9')
            return false;

        // Continue existing footnote sequence
        if (prevWasFootnote && prevRune >= '0' && prevRune <= '9')
            return true;

        // Not a footnote if after whitespace or opening brackets
        if (prevRune == 0 || prevRune == ' ' || prevRune == '\t' || prevRune == '\n' ||
            prevRune == '(' || prevRune == '[' || prevRune == '$' || prevRune == '#')
            return false;

        // Smaller than previous character suggests footnote
        if (prevCharSize > 0 && charSize < prevCharSize * 0.80f)
            return true;

        return false;
    }

    /// <summary>
    /// Checks if a bounding box is in the page margin area.
    /// </summary>
    public static bool IsInMarginArea(BBox bbox, BBox pageBBox, float thresholdPercent = DefaultMarginThreshold)
    {
        float pageHeight = pageBBox.Height;
        float threshold = pageHeight * thresholdPercent;

        // Top margin
        if (bbox.Y0 < pageBBox.Y0 + threshold)
            return true;

        // Bottom margin
        if (bbox.Y1 > pageBBox.Y1 - threshold)
            return true;

        return false;
    }

    /// <summary>
    /// Checks if a block is a narrow vertical strip (likely a sidebar/margin note).
    /// </summary>
    public static bool IsNarrowVerticalStrip(BBox bbox, float minWidth = 30.0f, float minHeight = 200.0f)
    {
        return bbox.Width < minWidth && bbox.Height > minHeight;
    }
}
