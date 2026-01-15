using PyMuPdf4LLM.FontMetrics;
using PyMuPdf4LLM.Models;
using PyMuPdf4LLM.TextProcessing;

namespace PyMuPdf4LLM.Classification;

/// <summary>
/// Block type classification based on font metrics and text analysis.
/// </summary>
public static class BlockClassifier
{
    /// <summary>
    /// Maximum text length for heading classification.
    /// </summary>
    public const int MaxHeadingLength = 160;

    /// <summary>
    /// Bold ratio threshold for heading detection.
    /// </summary>
    public const float HeadingBoldRatioThreshold = 0.35f;

    /// <summary>
    /// Bold ratio threshold for short bold text heading.
    /// </summary>
    public const float ShortBoldHeadingRatioThreshold = 0.8f;

    /// <summary>
    /// Maximum length for short bold heading.
    /// </summary>
    public const int MaxShortBoldHeadingLength = 80;

    /// <summary>
    /// Maximum line count for short bold heading.
    /// </summary>
    public const int MaxShortBoldHeadingLines = 2;

    /// <summary>
    /// Maximum text length for all-caps heading.
    /// </summary>
    public const int MaxAllCapsHeadingLength = 200;

    /// <summary>
    /// Monospace ratio threshold for code block detection.
    /// </summary>
    public const float CodeBlockMonoRatioThreshold = 0.8f;

    /// <summary>
    /// Minimum line count for code block detection.
    /// </summary>
    public const int MinCodeBlockLines = 2;

    /// <summary>
    /// Classifies a block based on its metrics and text content.
    /// </summary>
    public static (BlockType Type, int HeadingLevel) Classify(
        string? normalizedText,
        PageMetrics pageMetrics,
        float avgFontSize,
        float boldRatio,
        float monoRatio,
        int lineCount,
        int textLength)
    {
        // Check for list first (multi-line with bullet)
        if (lineCount > 1 && TextAnalyzer.StartsWithBullet(normalizedText))
            return (BlockType.List, 0);

        // Heading detection
        float headingThreshold = pageMetrics.MedianFontSize * 1.25f;
        bool headingCandidate = false;
        bool fontBasedCandidate = false;

        // Font size based heading
        if (avgFontSize >= headingThreshold && textLength > 0 && textLength <= MaxHeadingLength)
        {
            fontBasedCandidate = true;
            headingCandidate = true;
        }

        // Numeric heading prefix or keyword
        if (TextAnalyzer.StartsWithNumericHeading(normalizedText) ||
            TextAnalyzer.StartsWithHeadingKeyword(normalizedText))
        {
            headingCandidate = true;
        }

        // All-caps detection
        if (TextAnalyzer.IsAllCaps(normalizedText) && textLength > 0 && textLength <= MaxAllCapsHeadingLength)
        {
            headingCandidate = true;
        }

        // Bold with font-size criterion
        if (fontBasedCandidate && boldRatio >= HeadingBoldRatioThreshold)
        {
            headingCandidate = true;
        }

        // Short bold text
        if (!headingCandidate &&
            boldRatio >= ShortBoldHeadingRatioThreshold &&
            textLength > 0 && textLength <= MaxShortBoldHeadingLength &&
            lineCount <= MaxShortBoldHeadingLines)
        {
            headingCandidate = true;
        }

        // Disqualify if ends with sentence punctuation (unless other strong indicators)
        if (headingCandidate && TextAnalyzer.EndsWithPunctuation(normalizedText))
        {
            if (!fontBasedCandidate &&
                !TextAnalyzer.StartsWithNumericHeading(normalizedText) &&
                !TextAnalyzer.StartsWithHeadingKeyword(normalizedText))
            {
                headingCandidate = false;
            }
        }

        if (headingCandidate)
        {
            int level = DetermineHeadingLevel(avgFontSize);
            return (BlockType.Heading, level);
        }

        // Single-line list item
        if (TextAnalyzer.StartsWithBullet(normalizedText))
            return (BlockType.List, 0);

        // Empty text
        if (textLength == 0)
            return (BlockType.Other, 0);

        // Default to paragraph
        return (BlockType.Paragraph, 0);
    }

    /// <summary>
    /// Checks if a paragraph should be classified as a code block.
    /// </summary>
    public static bool ShouldBeCodeBlock(BlockType currentType, float monoRatio, int lineCount)
    {
        return currentType == BlockType.Paragraph &&
               monoRatio >= CodeBlockMonoRatioThreshold &&
               lineCount >= MinCodeBlockLines;
    }

    /// <summary>
    /// Determines heading level based on font size.
    /// </summary>
    public static int DetermineHeadingLevel(float fontSize)
    {
        if (fontSize >= 18.0f)
            return 1;
        if (fontSize >= 14.0f)
            return 2;
        if (fontSize >= 12.0f)
            return 3;
        return 4;
    }
}
