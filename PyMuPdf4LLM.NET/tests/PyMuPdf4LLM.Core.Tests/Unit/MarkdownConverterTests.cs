using NUnit.Framework;
using PyMuPdf4LLM.Models;
using PyMuPdf4LLM.Serialization;

namespace PyMuPdf4LLM.Core.Tests.Unit;

[TestFixture]
[Category("Unit")]
public class MarkdownConverterTests
{
    [Test]
    public void BlockToMarkdown_ConvertsHeading()
    {
        var block = new Block(
            type: BlockType.Heading,
            bbox: BBox.Empty,
            length: 5,
            spans: new[] { TextSpan.Simple("Title", 18) },
            level: 1);

        var md = MarkdownConverter.BlockToMarkdown(block);

        Assert.That(md, Is.EqualTo("# Title"));
    }

    [Test]
    public void BlockToMarkdown_ConvertsHeadingLevel2()
    {
        var block = new Block(
            type: BlockType.Heading,
            bbox: BBox.Empty,
            length: 7,
            spans: new[] { TextSpan.Simple("Section", 14) },
            level: 2);

        var md = MarkdownConverter.BlockToMarkdown(block);

        Assert.That(md, Is.EqualTo("## Section"));
    }

    [Test]
    public void BlockToMarkdown_ConvertsParagraph()
    {
        var block = new Block(
            type: BlockType.Paragraph,
            bbox: BBox.Empty,
            length: 11,
            spans: new[] { TextSpan.Simple("Hello world", 12) },
            lines: 1);

        var md = MarkdownConverter.BlockToMarkdown(block);

        Assert.That(md, Is.EqualTo("Hello world"));
    }

    [Test]
    public void BlockToMarkdown_ConvertsCodeBlock()
    {
        var block = new Block(
            type: BlockType.Code,
            bbox: BBox.Empty,
            length: 17,
            spans: new[] { TextSpan.Simple("def hello():\n    pass", 10) },
            lines: 2);

        var md = MarkdownConverter.BlockToMarkdown(block);

        Assert.That(md, Does.StartWith("```"));
        Assert.That(md, Does.EndWith("```"));
        Assert.That(md, Does.Contain("def hello():"));
    }

    [Test]
    public void BlockToMarkdown_ConvertsBulletedList()
    {
        var items = new[]
        {
            ListItem.Simple("Item 1", 12, ListType.Bulleted),
            ListItem.Simple("Item 2", 12, ListType.Bulleted)
        };

        var block = new Block(
            type: BlockType.List,
            bbox: BBox.Empty,
            length: 12,
            spans: Array.Empty<TextSpan>(),
            items: items);

        var md = MarkdownConverter.BlockToMarkdown(block);

        Assert.That(md, Does.Contain("- Item 1"));
        Assert.That(md, Does.Contain("- Item 2"));
    }

    [Test]
    public void BlockToMarkdown_ConvertsNumberedList()
    {
        var items = new[]
        {
            ListItem.Simple("First", 12, ListType.Numbered, prefix: "1."),
            ListItem.Simple("Second", 12, ListType.Numbered, prefix: "2.")
        };

        var block = new Block(
            type: BlockType.List,
            bbox: BBox.Empty,
            length: 11,
            spans: Array.Empty<TextSpan>(),
            items: items);

        var md = MarkdownConverter.BlockToMarkdown(block);

        Assert.That(md, Does.Contain("1. First"));
        Assert.That(md, Does.Contain("2. Second"));
    }

    [Test]
    public void BlockToMarkdown_ConvertsTable()
    {
        // Use valid BBox (not empty) so HasVisibleContent returns true
        var cellBBox = new BBox(0, 0, 100, 20);
        var cell1 = TableCell.Simple("Header 1", 12, cellBBox);
        var cell2 = TableCell.Simple("Header 2", 12, cellBBox);
        var cell3 = TableCell.Simple("Value 1", 12, cellBBox);
        var cell4 = TableCell.Simple("Value 2", 12, cellBBox);

        var rowBBox = new BBox(0, 0, 200, 20);
        var rows = new[]
        {
            new TableRow(rowBBox, new[] { cell1, cell2 }),
            new TableRow(rowBBox, new[] { cell3, cell4 })
        };

        var block = new Block(
            type: BlockType.Table,
            bbox: new BBox(0, 0, 200, 40),
            length: 0,
            spans: Array.Empty<TextSpan>(),
            rows: rows,
            rowCount: 2,
            colCount: 2,
            cellCount: 4);

        var md = MarkdownConverter.BlockToMarkdown(block);

        Assert.That(md, Does.Contain("| Header 1 | Header 2 |"));
        Assert.That(md, Does.Contain("| --- | --- |"));
        Assert.That(md, Does.Contain("| Value 1 | Value 2 |"));
    }

    [Test]
    public void BlockToMarkdown_AppliesBoldFormatting()
    {
        var span = new TextSpan(
            "Bold text",
            12,
            new TextStyle { Bold = true },
            BBox.Empty);

        var block = new Block(
            type: BlockType.Paragraph,
            bbox: BBox.Empty,
            length: 9,
            spans: new[] { span },
            lines: 1);

        var md = MarkdownConverter.BlockToMarkdown(block);

        Assert.That(md, Is.EqualTo("**Bold text**"));
    }

    [Test]
    public void BlockToMarkdown_AppliesItalicFormatting()
    {
        var span = new TextSpan(
            "Italic text",
            12,
            new TextStyle { Italic = true },
            BBox.Empty);

        var block = new Block(
            type: BlockType.Paragraph,
            bbox: BBox.Empty,
            length: 11,
            spans: new[] { span },
            lines: 1);

        var md = MarkdownConverter.BlockToMarkdown(block);

        Assert.That(md, Is.EqualTo("*Italic text*"));
    }

    [Test]
    public void BlockToMarkdown_AppliesCodeFormatting()
    {
        var span = new TextSpan(
            "code",
            10,
            new TextStyle { Monospace = true },
            BBox.Empty);

        var block = new Block(
            type: BlockType.Paragraph,
            bbox: BBox.Empty,
            length: 4,
            spans: new[] { span },
            lines: 1);

        var md = MarkdownConverter.BlockToMarkdown(block);

        Assert.That(md, Is.EqualTo("`code`"));
    }

    [Test]
    public void BlockToMarkdown_ConvertsLinks()
    {
        var span = new TextSpan(
            "Click here",
            12,
            TextStyle.Default,
            BBox.Empty,
            isLink: true,
            uri: "https://example.com");

        var block = new Block(
            type: BlockType.Paragraph,
            bbox: BBox.Empty,
            length: 10,
            spans: new[] { span },
            lines: 1);

        var md = MarkdownConverter.BlockToMarkdown(block);

        Assert.That(md, Is.EqualTo("[Click here](https://example.com)"));
    }
}
