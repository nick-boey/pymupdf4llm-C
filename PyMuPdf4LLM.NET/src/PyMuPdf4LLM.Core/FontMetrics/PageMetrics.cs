namespace PyMuPdf4LLM.FontMetrics;

/// <summary>
/// Computed font metrics for a page.
/// </summary>
public readonly struct PageMetrics
{
    /// <summary>
    /// The mode (most frequent) font size on the page.
    /// </summary>
    public float BodyFontSize { get; init; }

    /// <summary>
    /// The median font size on the page.
    /// </summary>
    public float MedianFontSize { get; init; }

    /// <summary>
    /// Default metrics when no font data is available.
    /// </summary>
    public static readonly PageMetrics Default = new()
    {
        BodyFontSize = 12.0f,
        MedianFontSize = 12.0f
    };

    /// <summary>
    /// Computes page metrics from font statistics.
    /// </summary>
    public static PageMetrics FromStats(FontStats stats)
    {
        float bodyFontSize = stats.Mode();
        float medianFontSize = stats.Median();

        if (bodyFontSize <= 0)
            bodyFontSize = 12.0f;
        if (medianFontSize <= 0)
            medianFontSize = bodyFontSize;

        return new PageMetrics
        {
            BodyFontSize = bodyFontSize,
            MedianFontSize = medianFontSize
        };
    }

    /// <summary>
    /// Gets the heading threshold (1.25x median font size).
    /// </summary>
    public float HeadingThreshold => MedianFontSize * 1.25f;

    public override string ToString() =>
        $"PageMetrics(body={BodyFontSize:F1}, median={MedianFontSize:F1}, heading_threshold={HeadingThreshold:F1})";
}
