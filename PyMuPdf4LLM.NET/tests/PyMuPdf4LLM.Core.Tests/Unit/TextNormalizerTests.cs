using NUnit.Framework;
using PyMuPdf4LLM.TextProcessing;

namespace PyMuPdf4LLM.Core.Tests.Unit;

[TestFixture]
[Category("Unit")]
public class TextNormalizerTests
{
    [Test]
    public void Normalize_CollapsesMultipleSpaces()
    {
        var result = TextNormalizer.Normalize("hello   world");
        Assert.That(result, Is.EqualTo("hello world"));
    }

    [Test]
    public void Normalize_ConvertsTabsToSpaces()
    {
        var result = TextNormalizer.Normalize("hello\tworld");
        Assert.That(result, Is.EqualTo("hello world"));
    }

    [Test]
    public void Normalize_RemovesTrailingSpaceBeforeNewline()
    {
        var result = TextNormalizer.Normalize("hello   \nworld");
        Assert.That(result, Is.EqualTo("hello\nworld"));
    }

    [Test]
    public void Normalize_CollapsesMultipleNewlines()
    {
        var result = TextNormalizer.Normalize("hello\n\n\nworld");
        Assert.That(result, Is.EqualTo("hello\nworld"));
    }

    [Test]
    public void Normalize_RemovesCarriageReturns()
    {
        var result = TextNormalizer.Normalize("hello\r\nworld");
        Assert.That(result, Is.EqualTo("hello\nworld"));
    }

    [Test]
    public void Normalize_TrimsTrailingWhitespace()
    {
        var result = TextNormalizer.Normalize("hello world   ");
        Assert.That(result, Is.EqualTo("hello world"));
    }

    [Test]
    public void Normalize_TrimsTrailingNewlines()
    {
        var result = TextNormalizer.Normalize("hello world\n\n");
        Assert.That(result, Is.EqualTo("hello world"));
    }

    [Test]
    public void Normalize_HandlesEmptyString()
    {
        Assert.That(TextNormalizer.Normalize(""), Is.EqualTo(""));
        Assert.That(TextNormalizer.Normalize(null), Is.EqualTo(""));
    }

    [Test]
    public void HasVisibleContent_ReturnsTrueForVisibleAscii()
    {
        Assert.That(TextNormalizer.HasVisibleContent("hello"), Is.True);
        Assert.That(TextNormalizer.HasVisibleContent("  a  "), Is.True);
        Assert.That(TextNormalizer.HasVisibleContent("123"), Is.True);
    }

    [Test]
    public void HasVisibleContent_ReturnsFalseForWhitespaceOnly()
    {
        Assert.That(TextNormalizer.HasVisibleContent("   "), Is.False);
        Assert.That(TextNormalizer.HasVisibleContent("\t\n\r"), Is.False);
        Assert.That(TextNormalizer.HasVisibleContent(""), Is.False);
        Assert.That(TextNormalizer.HasVisibleContent(null), Is.False);
    }

    [Test]
    public void CountUnicodeChars_CountsCodePoints()
    {
        Assert.That(TextNormalizer.CountUnicodeChars("hello"), Is.EqualTo(5));
        Assert.That(TextNormalizer.CountUnicodeChars(""), Is.EqualTo(0));
        Assert.That(TextNormalizer.CountUnicodeChars(null), Is.EqualTo(0));
    }

    [Test]
    public void CountUnicodeChars_HandlesEmoji()
    {
        // Emoji like 😀 is a single code point but 2 UTF-16 code units
        Assert.That(TextNormalizer.CountUnicodeChars("a😀b"), Is.EqualTo(3));
    }

    [Test]
    public void TrimWhitespace_TrimsCorrectly()
    {
        Assert.That(TextNormalizer.TrimWhitespace("  hello  "), Is.EqualTo("hello"));
        Assert.That(TextNormalizer.TrimWhitespace(null), Is.EqualTo(""));
    }
}
