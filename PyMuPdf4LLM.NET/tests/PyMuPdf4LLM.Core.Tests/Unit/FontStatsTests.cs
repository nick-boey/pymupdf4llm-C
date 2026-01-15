using NUnit.Framework;
using PyMuPdf4LLM.FontMetrics;

namespace PyMuPdf4LLM.Core.Tests.Unit;

[TestFixture]
[Category("Unit")]
public class FontStatsTests
{
    [Test]
    public void Mode_ReturnsDefaultForEmptyStats()
    {
        var stats = new FontStats();
        Assert.That(stats.Mode(), Is.EqualTo(12.0f));
    }

    [Test]
    public void Mode_ReturnsMostFrequentSize()
    {
        var stats = new FontStats();

        // Add some 12pt (most common)
        for (int i = 0; i < 100; i++)
            stats.Add(12.0f);

        // Add some 10pt
        for (int i = 0; i < 30; i++)
            stats.Add(10.0f);

        // Add some 14pt
        for (int i = 0; i < 20; i++)
            stats.Add(14.0f);

        Assert.That(stats.Mode(), Is.EqualTo(12.0f));
    }

    [Test]
    public void Median_ReturnsDefaultForEmptyStats()
    {
        var stats = new FontStats();
        Assert.That(stats.Median(), Is.EqualTo(12.0f));
    }

    [Test]
    public void Median_ReturnsMedianSize()
    {
        var stats = new FontStats();

        // Add 50 samples of 10pt
        for (int i = 0; i < 50; i++)
            stats.Add(10.0f);

        // Add 50 samples of 14pt
        for (int i = 0; i < 50; i++)
            stats.Add(14.0f);

        // Median should be around 10 or 14 depending on cumulative
        float median = stats.Median();
        Assert.That(median, Is.InRange(10.0f, 14.0f));
    }

    [Test]
    public void Add_IgnoresNonPositiveSizes()
    {
        var stats = new FontStats();
        stats.Add(0);
        stats.Add(-5);

        Assert.That(stats.TotalChars, Is.EqualTo(0));
    }

    [Test]
    public void Add_TracksCorrectCounts()
    {
        var stats = new FontStats();
        stats.Add(12.0f);
        stats.Add(12.0f);
        stats.Add(10.0f);

        Assert.That(stats.TotalChars, Is.EqualTo(3));
        Assert.That(stats.TotalSize, Is.EqualTo(34.0).Within(0.001));
    }

    [Test]
    public void GetCount_ReturnsCountAtBin()
    {
        var stats = new FontStats();
        stats.Add(12.0f);
        stats.Add(12.0f);
        stats.Add(12.0f);
        stats.Add(10.0f);

        Assert.That(stats.GetCount(12), Is.EqualTo(3));
        Assert.That(stats.GetCount(10), Is.EqualTo(1));
        Assert.That(stats.GetCount(14), Is.EqualTo(0));
    }

    [Test]
    public void Reset_ClearsAllData()
    {
        var stats = new FontStats();
        stats.Add(12.0f);
        stats.Add(12.0f);

        stats.Reset();

        Assert.That(stats.TotalChars, Is.EqualTo(0));
        Assert.That(stats.TotalSize, Is.EqualTo(0));
        Assert.That(stats.Mode(), Is.EqualTo(12.0f)); // Default
    }
}
