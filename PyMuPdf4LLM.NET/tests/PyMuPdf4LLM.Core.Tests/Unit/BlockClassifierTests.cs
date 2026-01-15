using NUnit.Framework;
using PyMuPdf4LLM.Classification;
using PyMuPdf4LLM.FontMetrics;
using PyMuPdf4LLM.Models;

namespace PyMuPdf4LLM.Core.Tests.Unit;

[TestFixture]
[Category("Unit")]
public class BlockClassifierTests
{
    private PageMetrics _defaultMetrics;

    [SetUp]
    public void Setup()
    {
        _defaultMetrics = new PageMetrics
        {
            BodyFontSize = 12.0f,
            MedianFontSize = 12.0f
        };
    }

    [Test]
    public void Classify_ReturnsHeadingForLargeFontSize()
    {
        // 18pt is >= 12pt * 1.25 = 15pt threshold
        var (type, level) = BlockClassifier.Classify(
            "Chapter Title",
            _defaultMetrics,
            avgFontSize: 18.0f,
            boldRatio: 0.0f,
            monoRatio: 0.0f,
            lineCount: 1,
            textLength: 13);

        Assert.That(type, Is.EqualTo(BlockType.Heading));
        Assert.That(level, Is.EqualTo(1));
    }

    [Test]
    public void Classify_ReturnsHeadingForNumericPrefix()
    {
        var (type, level) = BlockClassifier.Classify(
            "1.2 Section Name",
            _defaultMetrics,
            avgFontSize: 12.0f,
            boldRatio: 0.0f,
            monoRatio: 0.0f,
            lineCount: 1,
            textLength: 16);

        Assert.That(type, Is.EqualTo(BlockType.Heading));
    }

    [Test]
    public void Classify_ReturnsHeadingForKeyword()
    {
        var (type, level) = BlockClassifier.Classify(
            "Chapter 1: Introduction",
            _defaultMetrics,
            avgFontSize: 12.0f,
            boldRatio: 0.0f,
            monoRatio: 0.0f,
            lineCount: 1,
            textLength: 23);

        Assert.That(type, Is.EqualTo(BlockType.Heading));
    }

    [Test]
    public void Classify_ReturnsHeadingForAllCaps()
    {
        var (type, level) = BlockClassifier.Classify(
            "INTRODUCTION",
            _defaultMetrics,
            avgFontSize: 12.0f,
            boldRatio: 0.0f,
            monoRatio: 0.0f,
            lineCount: 1,
            textLength: 12);

        Assert.That(type, Is.EqualTo(BlockType.Heading));
    }

    [Test]
    public void Classify_ReturnsHeadingForShortBoldText()
    {
        var (type, level) = BlockClassifier.Classify(
            "Section Title",
            _defaultMetrics,
            avgFontSize: 12.0f,
            boldRatio: 0.85f,
            monoRatio: 0.0f,
            lineCount: 1,
            textLength: 13);

        Assert.That(type, Is.EqualTo(BlockType.Heading));
    }

    [Test]
    public void Classify_ReturnsListForMultiLineBullet()
    {
        var (type, level) = BlockClassifier.Classify(
            "- Item 1\n- Item 2",
            _defaultMetrics,
            avgFontSize: 12.0f,
            boldRatio: 0.0f,
            monoRatio: 0.0f,
            lineCount: 2,
            textLength: 17);

        Assert.That(type, Is.EqualTo(BlockType.List));
    }

    [Test]
    public void Classify_ReturnsListForSingleLineBullet()
    {
        var (type, level) = BlockClassifier.Classify(
            "- Single item",
            _defaultMetrics,
            avgFontSize: 12.0f,
            boldRatio: 0.0f,
            monoRatio: 0.0f,
            lineCount: 1,
            textLength: 13);

        Assert.That(type, Is.EqualTo(BlockType.List));
    }

    [Test]
    public void Classify_ReturnsParagraphForNormalText()
    {
        var (type, level) = BlockClassifier.Classify(
            "This is a normal paragraph of text that doesn't match any special patterns.",
            _defaultMetrics,
            avgFontSize: 12.0f,
            boldRatio: 0.0f,
            monoRatio: 0.0f,
            lineCount: 1,
            textLength: 75);

        Assert.That(type, Is.EqualTo(BlockType.Paragraph));
    }

    [Test]
    public void Classify_ReturnsOtherForEmptyText()
    {
        var (type, level) = BlockClassifier.Classify(
            "",
            _defaultMetrics,
            avgFontSize: 12.0f,
            boldRatio: 0.0f,
            monoRatio: 0.0f,
            lineCount: 0,
            textLength: 0);

        Assert.That(type, Is.EqualTo(BlockType.Other));
    }

    [Test]
    public void Classify_DisqualifiesHeadingEndingWithPunctuation()
    {
        // Without strong indicators, punctuation disqualifies heading
        var (type, level) = BlockClassifier.Classify(
            "This is a sentence.",
            _defaultMetrics,
            avgFontSize: 12.0f,
            boldRatio: 0.5f,
            monoRatio: 0.0f,
            lineCount: 1,
            textLength: 19);

        Assert.That(type, Is.EqualTo(BlockType.Paragraph));
    }

    [Test]
    public void DetermineHeadingLevel_ReturnsCorrectLevels()
    {
        Assert.That(BlockClassifier.DetermineHeadingLevel(24.0f), Is.EqualTo(1));
        Assert.That(BlockClassifier.DetermineHeadingLevel(18.0f), Is.EqualTo(1));
        Assert.That(BlockClassifier.DetermineHeadingLevel(16.0f), Is.EqualTo(2));
        Assert.That(BlockClassifier.DetermineHeadingLevel(14.0f), Is.EqualTo(2));
        Assert.That(BlockClassifier.DetermineHeadingLevel(12.0f), Is.EqualTo(3));
        Assert.That(BlockClassifier.DetermineHeadingLevel(10.0f), Is.EqualTo(4));
    }

    [Test]
    public void ShouldBeCodeBlock_ReturnsTrueForMonospaceParagraph()
    {
        Assert.That(
            BlockClassifier.ShouldBeCodeBlock(BlockType.Paragraph, monoRatio: 0.85f, lineCount: 3),
            Is.True);
    }

    [Test]
    public void ShouldBeCodeBlock_ReturnsFalseForSingleLine()
    {
        Assert.That(
            BlockClassifier.ShouldBeCodeBlock(BlockType.Paragraph, monoRatio: 0.85f, lineCount: 1),
            Is.False);
    }

    [Test]
    public void ShouldBeCodeBlock_ReturnsFalseForLowMonoRatio()
    {
        Assert.That(
            BlockClassifier.ShouldBeCodeBlock(BlockType.Paragraph, monoRatio: 0.5f, lineCount: 3),
            Is.False);
    }
}
