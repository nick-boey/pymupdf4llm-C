using PyMuPdf4LLM.Extraction;
using PyMuPdf4LLM.Models;
using PyMuPdf4LLM.Serialization;

namespace PyMuPdf4LLM;

/// <summary>
/// Public API for PDF extraction to JSON and Markdown.
/// </summary>
public sealed class PdfExtractor : IDisposable
{
    private readonly Func<IMuPdfWrapper> _wrapperFactory;
    private bool _disposed;

    /// <summary>
    /// Creates a new PDF extractor with the default MuPDF wrapper.
    /// </summary>
    public PdfExtractor() : this(() => new MuPdfNetWrapper())
    {
    }

    /// <summary>
    /// Creates a new PDF extractor with a custom wrapper factory (for testing).
    /// </summary>
    public PdfExtractor(Func<IMuPdfWrapper> wrapperFactory)
    {
        _wrapperFactory = wrapperFactory ?? throw new ArgumentNullException(nameof(wrapperFactory));
    }

    /// <summary>
    /// Extracts PDF content to JSON format.
    /// </summary>
    /// <param name="pdfPath">Path to the PDF file.</param>
    /// <param name="outputPath">Optional output file path. If null, returns JSON string.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>JSON string if outputPath is null, otherwise the output file path.</returns>
    public async Task<string> ExtractToJsonAsync(
        string pdfPath,
        string? outputPath = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();

        var pages = new List<(int PageNumber, IReadOnlyList<Block> Blocks)>();
        int pageNumber = 0;

        await foreach (var pageBlocks in ExtractPagesAsync(pdfPath, cancellationToken))
        {
            pages.Add((pageNumber, pageBlocks));
            pageNumber++;
        }

        string json = BlockJsonSerializer.SerializePages(pages);

        if (outputPath != null)
        {
            await File.WriteAllTextAsync(outputPath, json, cancellationToken);
            return outputPath;
        }

        return json;
    }

    /// <summary>
    /// Extracts PDF content to Markdown format.
    /// </summary>
    /// <param name="pdfPath">Path to the PDF file.</param>
    /// <param name="outputPath">Optional output file path. If null, returns Markdown string.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Markdown string if outputPath is null, otherwise the output file path.</returns>
    public async Task<string> ExtractToMarkdownAsync(
        string pdfPath,
        string? outputPath = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();

        var allPages = new List<IReadOnlyList<Block>>();

        await foreach (var pageBlocks in ExtractPagesAsync(pdfPath, cancellationToken))
        {
            allPages.Add(pageBlocks);
        }

        string markdown = MarkdownConverter.PagesToMarkdown(allPages);

        if (outputPath != null)
        {
            await File.WriteAllTextAsync(outputPath, markdown, cancellationToken);
            return outputPath;
        }

        return markdown;
    }

    /// <summary>
    /// Streaming API: extracts pages one at a time for memory efficiency.
    /// </summary>
    /// <param name="pdfPath">Path to the PDF file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Async enumerable of page blocks.</returns>
    public async IAsyncEnumerable<IReadOnlyList<Block>> ExtractPagesAsync(
        string pdfPath,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();

        if (!File.Exists(pdfPath))
            throw new FileNotFoundException("PDF file not found", pdfPath);

        using var wrapper = _wrapperFactory();
        wrapper.Open(pdfPath);
        int pageCount = wrapper.PageCount;

        for (int pageIndex = 0; pageIndex < pageCount; pageIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var blocks = await Task.Run(() => ExtractPageBlocks(wrapper, pageIndex), cancellationToken);
            yield return blocks;
        }
    }

    /// <summary>
    /// Converts block data to markdown string.
    /// </summary>
    public string BlocksToMarkdown(IEnumerable<Block> blocks)
    {
        return MarkdownConverter.BlocksToMarkdown(blocks);
    }

    /// <summary>
    /// Extracts blocks from a single page.
    /// </summary>
    private IReadOnlyList<Block> ExtractPageBlocks(IMuPdfWrapper wrapper, int pageIndex)
    {
        var pageBBox = wrapper.GetPageBounds(pageIndex);
        var pageBlockData = wrapper.ExtractPageBlocks(pageIndex);

        // Collect font statistics
        var fontStats = new FontMetrics.FontStats();
        foreach (var blockData in pageBlockData)
        {
            foreach (var line in blockData.Lines)
            {
                foreach (var span in line.Spans)
                {
                    fontStats.Add(span.FontSize);
                }
            }
        }
        var pageMetrics = FontMetrics.PageMetrics.FromStats(fontStats);

        // Extract text blocks
        var blocks = new List<Block>();

        foreach (var blockData in pageBlockData)
        {
            var block = ProcessTextBlock(blockData, pageMetrics, pageBBox);
            if (block != null && block.HasVisibleContent())
            {
                blocks.Add(block);
            }
        }

        return blocks;
    }

    private Block? ProcessTextBlock(
        PageBlockData blockData,
        FontMetrics.PageMetrics pageMetrics,
        BBox pageBBox)
    {
        // Only process text blocks (type 0)
        if (blockData.Type != 0)
            return null;

        var bbox = blockData.BBox;

        // Extract spans from lines
        var spans = new List<TextSpan>();
        var textBuilder = new System.Text.StringBuilder();
        int lineCount = 0;
        float fontSizeSum = 0;
        int charCount = 0;
        int boldCount = 0;
        int italicCount = 0;
        int monoCount = 0;

        foreach (var lineData in blockData.Lines)
        {
            lineCount++;

            foreach (var spanData in lineData.Spans)
            {
                var span = ProcessSpan(spanData);
                if (span != null)
                {
                    spans.Add(span);
                    textBuilder.Append(span.Text);
                    fontSizeSum += span.FontSize * span.Text.Length;
                    charCount += span.Text.Length;
                    if (span.Style.Bold) boldCount += span.Text.Length;
                    if (span.Style.Italic) italicCount += span.Text.Length;
                    if (span.Style.Monospace) monoCount += span.Text.Length;
                }
            }

            if (lineCount < blockData.Lines.Count)
                textBuilder.Append('\n');
        }

        if (spans.Count == 0)
            return null;

        string text = textBuilder.ToString();
        int textLength = TextProcessing.TextNormalizer.CountUnicodeChars(text);
        float avgFontSize = charCount > 0 ? fontSizeSum / charCount : 12f;
        float boldRatio = charCount > 0 ? (float)boldCount / charCount : 0f;
        float monoRatio = charCount > 0 ? (float)monoCount / charCount : 0f;

        // Classify the block
        var (blockType, headingLevel) = Classification.BlockClassifier.Classify(
            text, pageMetrics, avgFontSize, boldRatio, monoRatio, lineCount, textLength);

        // Check for code block
        if (Classification.BlockClassifier.ShouldBeCodeBlock(blockType, monoRatio, lineCount))
            blockType = BlockType.Code;

        // Filter margin content
        if (Classification.PositionDetector.IsInMarginArea(bbox, pageBBox))
        {
            if (textLength < 200 && TextProcessing.TextAnalyzer.IsLonePageNumber(text))
                return null;
        }

        return new Block(
            type: blockType,
            bbox: bbox,
            length: textLength,
            spans: spans,
            lines: blockType == BlockType.Paragraph || blockType == BlockType.Code ? lineCount : null,
            level: blockType == BlockType.Heading ? headingLevel : null
        );
    }

    private TextSpan? ProcessSpan(PageSpanData spanData)
    {
        string text = spanData.Text;
        if (string.IsNullOrWhiteSpace(text))
            return null;

        float fontSize = spanData.FontSize;

        // Get font flags
        int flags = spanData.Flags;
        bool isBold = (flags & 16) != 0; // Bold flag
        bool isItalic = (flags & 2) != 0; // Italic flag
        bool isMonospace = (flags & 8) != 0; // Monospace flag

        var style = new TextStyle
        {
            Bold = isBold,
            Italic = isItalic,
            Monospace = isMonospace
        };

        return new TextSpan(text, fontSize, style, spanData.BBox);
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(PdfExtractor));
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
        }
    }
}
