namespace PyMuPdf4LLM.FontMetrics;

/// <summary>
/// Font size statistics collector using histogram binning.
/// </summary>
public sealed class FontStats
{
    /// <summary>Number of histogram bins (supports font sizes 0-511pt).</summary>
    public const int BinCount = 512;

    private readonly int[] _counts = new int[BinCount];
    private double _totalSize;
    private int _totalChars;

    /// <summary>
    /// Gets the total number of characters counted.
    /// </summary>
    public int TotalChars => _totalChars;

    /// <summary>
    /// Gets the sum of all font sizes.
    /// </summary>
    public double TotalSize => _totalSize;

    /// <summary>
    /// Resets all statistics.
    /// </summary>
    public void Reset()
    {
        Array.Clear(_counts, 0, _counts.Length);
        _totalSize = 0;
        _totalChars = 0;
    }

    /// <summary>
    /// Adds a font size sample.
    /// </summary>
    public void Add(float size)
    {
        if (size <= 0)
            return;

        int idx = (int)Math.Round(size);
        idx = Math.Clamp(idx, 0, BinCount - 1);

        _counts[idx]++;
        _totalSize += size;
        _totalChars++;
    }

    /// <summary>
    /// Gets the mode (most frequent) font size.
    /// </summary>
    public float Mode()
    {
        if (_totalChars == 0)
            return 12.0f;

        int bestIdx = 0;
        int bestCount = 0;

        for (int i = 0; i < BinCount; i++)
        {
            if (_counts[i] > bestCount)
            {
                bestCount = _counts[i];
                bestIdx = i;
            }
        }

        if (bestIdx == 0 && bestCount == 0)
            return (float)(_totalSize / (_totalChars > 0 ? _totalChars : 1));

        return bestIdx;
    }

    /// <summary>
    /// Gets the median font size.
    /// </summary>
    public float Median()
    {
        if (_totalChars == 0)
            return 12.0f;

        int midpoint = _totalChars / 2;
        int cumulative = 0;

        for (int i = 0; i < BinCount; i++)
        {
            cumulative += _counts[i];
            if (cumulative > midpoint)
                return i;
        }

        return (float)(_totalSize / (_totalChars > 0 ? _totalChars : 1));
    }

    /// <summary>
    /// Gets the count at a specific bin index.
    /// </summary>
    public int GetCount(int index)
    {
        if (index < 0 || index >= BinCount)
            return 0;
        return _counts[index];
    }
}
