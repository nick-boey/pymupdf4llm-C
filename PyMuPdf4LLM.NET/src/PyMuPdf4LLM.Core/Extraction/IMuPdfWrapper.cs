using PyMuPdf4LLM.Models;

namespace PyMuPdf4LLM.Extraction;

/// <summary>
/// Abstraction for MuPDF document operations to allow mocking and version independence.
/// </summary>
public interface IMuPdfWrapper : IDisposable
{
    /// <summary>
    /// Opens a PDF document.
    /// </summary>
    void Open(string path);

    /// <summary>
    /// Gets the number of pages in the document.
    /// </summary>
    int PageCount { get; }

    /// <summary>
    /// Gets the bounding box of a page.
    /// </summary>
    BBox GetPageBounds(int pageIndex);

    /// <summary>
    /// Extracts structured text data from a page.
    /// </summary>
    IReadOnlyList<PageBlockData> ExtractPageBlocks(int pageIndex);
}

/// <summary>
/// Block data extracted from a PDF page.
/// </summary>
public sealed class PageBlockData
{
    public int Type { get; init; }
    public BBox BBox { get; init; }
    public IReadOnlyList<PageLineData> Lines { get; init; } = Array.Empty<PageLineData>();
}

/// <summary>
/// Line data within a block.
/// </summary>
public sealed class PageLineData
{
    public BBox BBox { get; init; }
    public IReadOnlyList<PageSpanData> Spans { get; init; } = Array.Empty<PageSpanData>();
}

/// <summary>
/// Span data within a line.
/// </summary>
public sealed class PageSpanData
{
    public string Text { get; init; } = string.Empty;
    public float FontSize { get; init; }
    public int Flags { get; init; }
    public BBox BBox { get; init; }
}
