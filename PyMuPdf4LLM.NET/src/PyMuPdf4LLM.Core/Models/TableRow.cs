namespace PyMuPdf4LLM.Models;

/// <summary>
/// A single row in a table.
/// </summary>
public sealed class TableRow
{
    /// <summary>Row bounding box.</summary>
    public BBox BBox { get; }

    /// <summary>Cells in this row.</summary>
    public IReadOnlyList<TableCell> Cells { get; }

    /// <summary>
    /// Creates a new table row.
    /// </summary>
    public TableRow(BBox bbox, IReadOnlyList<TableCell> cells)
    {
        BBox = bbox;
        Cells = cells ?? throw new ArgumentNullException(nameof(cells));
    }

    /// <summary>
    /// Returns true if this row has any visible cells.
    /// </summary>
    public bool HasVisibleContent() => Cells.Any(c => c.HasVisibleContent());

    /// <summary>
    /// Gets the number of cells in this row.
    /// </summary>
    public int CellCount => Cells.Count;

    public override string ToString() => $"Row({Cells.Count} cells)";
}
