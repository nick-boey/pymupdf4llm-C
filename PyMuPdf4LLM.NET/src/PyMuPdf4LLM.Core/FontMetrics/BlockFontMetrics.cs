namespace PyMuPdf4LLM.FontMetrics;

/// <summary>
/// Font metrics calculated for a single block.
/// </summary>
public sealed class BlockFontMetrics
{
    /// <summary>Total characters in the block.</summary>
    public int TotalChars { get; set; }

    /// <summary>Sum of all font sizes.</summary>
    public float FontSizeSum { get; set; }

    /// <summary>Number of bold characters.</summary>
    public int BoldChars { get; set; }

    /// <summary>Number of italic characters.</summary>
    public int ItalicChars { get; set; }

    /// <summary>Number of monospace characters.</summary>
    public int MonoChars { get; set; }

    /// <summary>Number of strikeout characters.</summary>
    public int StrikeoutChars { get; set; }

    /// <summary>Number of superscript characters.</summary>
    public int SuperscriptChars { get; set; }

    /// <summary>Whether block contains any superscript.</summary>
    public bool HasSuperscript { get; set; }

    /// <summary>
    /// Gets the average font size.
    /// </summary>
    public float AverageFontSize =>
        TotalChars > 0 ? FontSizeSum / TotalChars : 0f;

    /// <summary>
    /// Gets the ratio of bold characters.
    /// </summary>
    public float BoldRatio =>
        TotalChars > 0 ? (float)BoldChars / TotalChars : 0f;

    /// <summary>
    /// Gets the ratio of italic characters.
    /// </summary>
    public float ItalicRatio =>
        TotalChars > 0 ? (float)ItalicChars / TotalChars : 0f;

    /// <summary>
    /// Gets the ratio of monospace characters.
    /// </summary>
    public float MonoRatio =>
        TotalChars > 0 ? (float)MonoChars / TotalChars : 0f;

    /// <summary>
    /// Gets the ratio of strikeout characters.
    /// </summary>
    public float StrikeoutRatio =>
        TotalChars > 0 ? (float)StrikeoutChars / TotalChars : 0f;

    /// <summary>
    /// Resets all metrics to zero.
    /// </summary>
    public void Reset()
    {
        TotalChars = 0;
        FontSizeSum = 0;
        BoldChars = 0;
        ItalicChars = 0;
        MonoChars = 0;
        StrikeoutChars = 0;
        SuperscriptChars = 0;
        HasSuperscript = false;
    }
}
