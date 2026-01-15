using NUnit.Framework;
using PyMuPdf4LLM.TextProcessing;

namespace PyMuPdf4LLM.Core.Tests.Unit;

[TestFixture]
[Category("Unit")]
public class TextAnalyzerTests
{
    [TestCase("Hello.", true)]
    [TestCase("Hello!", true)]
    [TestCase("Hello?", true)]
    [TestCase("Hello:", true)]
    [TestCase("Hello;", true)]
    [TestCase("Hello. ", true)]
    [TestCase("Hello", false)]
    [TestCase("Hello,", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public void EndsWithPunctuation_DetectsCorrectly(string? text, bool expected)
    {
        Assert.That(TextAnalyzer.EndsWithPunctuation(text), Is.EqualTo(expected));
    }

    [TestCase("HELLO WORLD", true)]
    [TestCase("HELLO", true)]
    [TestCase("Hello World", false)]
    [TestCase("hello", false)]
    [TestCase("HELLO123", true)]
    [TestCase("123", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public void IsAllCaps_DetectsCorrectly(string? text, bool expected)
    {
        Assert.That(TextAnalyzer.IsAllCaps(text), Is.EqualTo(expected));
    }

    [TestCase("Chapter 1", true)]
    [TestCase("CHAPTER One", true)]
    [TestCase("Section 2.1", true)]
    [TestCase("Appendix A", true)]
    [TestCase("Introduction", false)]
    [TestCase("The Chapter", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public void StartsWithHeadingKeyword_DetectsCorrectly(string? text, bool expected)
    {
        Assert.That(TextAnalyzer.StartsWithHeadingKeyword(text), Is.EqualTo(expected));
    }

    [TestCase("1. Introduction", true)]
    [TestCase("1.2 Section", true)]
    [TestCase("1.2.3 Subsection", true)]
    [TestCase("10) Item", true)]
    [TestCase("1- Item", true)]
    [TestCase("Introduction", false)]
    [TestCase("3.14159", false)]
    [TestCase("1", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public void StartsWithNumericHeading_DetectsCorrectly(string? text, bool expected)
    {
        Assert.That(TextAnalyzer.StartsWithNumericHeading(text), Is.EqualTo(expected));
    }

    [TestCase("- Item", true)]
    [TestCase("* Item", true)]
    [TestCase("1. Item", true)]
    [TestCase("a. Item", true)]
    [TestCase("i. Item", true)]
    [TestCase("(1) Item", true)]
    [TestCase("Item", false)]
    [TestCase("-Item", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public void StartsWithBullet_DetectsCorrectly(string? text, bool expected)
    {
        Assert.That(TextAnalyzer.StartsWithBullet(text), Is.EqualTo(expected));
    }

    [TestCase("1", true)]
    [TestCase("12", true)]
    [TestCase("123", true)]
    [TestCase("1234", true)]
    [TestCase("12345", false)]
    [TestCase("1a", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public void IsLonePageNumber_DetectsCorrectly(string? text, bool expected)
    {
        Assert.That(TextAnalyzer.IsLonePageNumber(text), Is.EqualTo(expected));
    }

    [Test]
    public void ExtractNumberedPrefix_ExtractsDigitPrefix()
    {
        var (found, prefix) = TextAnalyzer.ExtractNumberedPrefix("1. Item");
        Assert.That(found, Is.True);
        Assert.That(prefix, Is.EqualTo("1."));
    }

    [Test]
    public void ExtractNumberedPrefix_ExtractsLetterPrefix()
    {
        var (found, prefix) = TextAnalyzer.ExtractNumberedPrefix("a. Item");
        Assert.That(found, Is.True);
        Assert.That(prefix, Is.EqualTo("a."));
    }

    [Test]
    public void ExtractNumberedPrefix_ExtractsRomanPrefix()
    {
        var (found, prefix) = TextAnalyzer.ExtractNumberedPrefix("iv. Item");
        Assert.That(found, Is.True);
        Assert.That(prefix, Is.EqualTo("iv."));
    }

    [Test]
    public void ExtractNumberedPrefix_ReturnsFalseForNonList()
    {
        var (found, prefix) = TextAnalyzer.ExtractNumberedPrefix("Regular text");
        Assert.That(found, Is.False);
        Assert.That(prefix, Is.Null);
    }
}
