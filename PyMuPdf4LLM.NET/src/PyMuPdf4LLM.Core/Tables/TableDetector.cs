using PyMuPdf4LLM.Models;

namespace PyMuPdf4LLM.Tables;

/// <summary>
/// Grid-based table detection from horizontal and vertical edges.
/// </summary>
public static class TableDetector
{
    /// <summary>Minimum edge length in points.</summary>
    public const float MinEdgeLength = 3.0f;

    /// <summary>Maximum edge width in points.</summary>
    public const float MaxEdgeWidth = 3.0f;

    /// <summary>Minimum number of horizontal edges for a valid table.</summary>
    public const int MinHorizontalEdges = 3;

    /// <summary>Minimum number of vertical edges for a valid table.</summary>
    public const int MinVerticalEdges = 3;

    /// <summary>Snap tolerance as ratio of page width.</summary>
    public const double SnapToleranceRatio = 0.05;

    /// <summary>Join tolerance as ratio of page width.</summary>
    public const double JoinToleranceRatio = 0.02;

    /// <summary>Intersection tolerance in points.</summary>
    public const float IntersectionTolerance = 1.0f;

    /// <summary>
    /// Checks if there are enough edges to potentially form a table grid.
    /// </summary>
    public static bool HasPotentialGrid(int horizontalEdgeCount, int verticalEdgeCount)
    {
        return horizontalEdgeCount >= MinHorizontalEdges && verticalEdgeCount >= MinVerticalEdges;
    }

    /// <summary>
    /// Merges overlapping edges of the same orientation.
    /// </summary>
    public static List<Edge> MergeEdges(List<Edge> edges, double snapTolerance, double joinTolerance)
    {
        if (edges.Count == 0)
            return new List<Edge>();

        // Group edges by approximate position
        var grouped = new Dictionary<int, List<Edge>>();
        foreach (var edge in edges)
        {
            int key = (int)Math.Round(edge.Position / snapTolerance);
            if (!grouped.TryGetValue(key, out var list))
            {
                list = new List<Edge>();
                grouped[key] = list;
            }
            list.Add(edge);
        }

        var result = new List<Edge>();
        foreach (var group in grouped.Values)
        {
            // Sort by range start
            var sorted = group.OrderBy(e => e.RangeStart).ToList();

            // Merge overlapping/touching edges
            var merged = new List<Edge>();
            Edge? current = null;

            foreach (var edge in sorted)
            {
                if (current == null)
                {
                    current = edge;
                    continue;
                }

                // Check if edges can be joined
                float gap = edge.RangeStart - current.Value.RangeEnd;
                if (gap <= joinTolerance)
                {
                    // Extend current edge
                    float avgPos = (current.Value.Position + edge.Position) / 2;
                    current = current.Value.Orientation == 'h'
                        ? Edge.Horizontal(current.Value.RangeStart, avgPos, Math.Max(current.Value.RangeEnd, edge.RangeEnd))
                        : Edge.Vertical(avgPos, current.Value.RangeStart, Math.Max(current.Value.RangeEnd, edge.RangeEnd));
                }
                else
                {
                    merged.Add(current.Value);
                    current = edge;
                }
            }

            if (current != null)
                merged.Add(current.Value);

            result.AddRange(merged);
        }

        return result;
    }

    /// <summary>
    /// Finds intersection points between horizontal and vertical edges.
    /// </summary>
    public static List<(float X, float Y)> FindIntersections(
        List<Edge> horizontalEdges,
        List<Edge> verticalEdges,
        float tolerance = IntersectionTolerance)
    {
        var intersections = new HashSet<(int, int)>();
        var result = new List<(float, float)>();

        foreach (var hEdge in horizontalEdges)
        {
            foreach (var vEdge in verticalEdges)
            {
                // Check if vertical edge crosses horizontal edge's y position
                if (vEdge.Y0 - tolerance <= hEdge.Y0 && vEdge.Y1 + tolerance >= hEdge.Y0)
                {
                    // Check if horizontal edge crosses vertical edge's x position
                    if (hEdge.X0 - tolerance <= vEdge.X0 && hEdge.X1 + tolerance >= vEdge.X0)
                    {
                        // Found intersection
                        int keyX = (int)Math.Round(vEdge.X0);
                        int keyY = (int)Math.Round(hEdge.Y0);

                        if (intersections.Add((keyX, keyY)))
                        {
                            result.Add((vEdge.X0, hEdge.Y0));
                        }
                    }
                }
            }
        }

        return result;
    }

    /// <summary>
    /// Builds cells from intersection points.
    /// </summary>
    public static List<BBox> BuildCells(List<(float X, float Y)> intersections, BBox pageBounds)
    {
        if (intersections.Count < 4)
            return new List<BBox>();

        // Get unique x and y coordinates
        var xCoords = intersections.Select(p => p.X).Distinct().OrderBy(x => x).ToList();
        var yCoords = intersections.Select(p => p.Y).Distinct().OrderBy(y => y).ToList();

        if (xCoords.Count < 2 || yCoords.Count < 2)
            return new List<BBox>();

        var cells = new List<BBox>();
        var intersectionSet = new HashSet<(int, int)>(
            intersections.Select(p => ((int)Math.Round(p.X), (int)Math.Round(p.Y)))
        );

        // Build cells from adjacent coordinates
        for (int yi = 0; yi < yCoords.Count - 1; yi++)
        {
            for (int xi = 0; xi < xCoords.Count - 1; xi++)
            {
                float x0 = xCoords[xi];
                float y0 = yCoords[yi];
                float x1 = xCoords[xi + 1];
                float y1 = yCoords[yi + 1];

                // Check all four corners exist as intersections
                int rx0 = (int)Math.Round(x0);
                int ry0 = (int)Math.Round(y0);
                int rx1 = (int)Math.Round(x1);
                int ry1 = (int)Math.Round(y1);

                if (intersectionSet.Contains((rx0, ry0)) &&
                    intersectionSet.Contains((rx1, ry0)) &&
                    intersectionSet.Contains((rx0, ry1)) &&
                    intersectionSet.Contains((rx1, ry1)))
                {
                    var cell = new BBox(x0, y0, x1, y1);

                    // Validate cell is within page bounds
                    if (cell.X0 >= pageBounds.X0 - 10 && cell.X1 <= pageBounds.X1 + 10 &&
                        cell.Y0 >= pageBounds.Y0 - 10 && cell.Y1 <= pageBounds.Y1 + 10)
                    {
                        // Clamp to page bounds
                        cells.Add(new BBox(
                            Math.Max(cell.X0, pageBounds.X0),
                            Math.Max(cell.Y0, pageBounds.Y0),
                            Math.Min(cell.X1, pageBounds.X1),
                            Math.Min(cell.Y1, pageBounds.Y1)
                        ));
                    }
                }
            }
        }

        return cells;
    }

    /// <summary>
    /// Groups cells into table rows.
    /// </summary>
    public static List<List<BBox>> GroupCellsIntoRows(List<BBox> cells, float tolerance = 2.0f)
    {
        if (cells.Count == 0)
            return new List<List<BBox>>();

        // Group by y0 coordinate
        var rows = new Dictionary<int, List<BBox>>();
        foreach (var cell in cells)
        {
            int key = (int)Math.Round(cell.Y0 / tolerance);
            if (!rows.TryGetValue(key, out var row))
            {
                row = new List<BBox>();
                rows[key] = row;
            }
            row.Add(cell);
        }

        // Sort rows by y position, cells by x position
        return rows
            .OrderBy(kv => kv.Key)
            .Select(kv => kv.Value.OrderBy(c => c.X0).ToList())
            .ToList();
    }

    /// <summary>
    /// Validates a table structure.
    /// </summary>
    public static bool ValidateTable(List<List<BBox>> rows, BBox pageBounds)
    {
        if (rows.Count < 2)
            return false;

        // Check all rows have same column count (or close)
        var colCounts = rows.Select(r => r.Count).ToList();
        int maxCols = colCounts.Max();
        int minCols = colCounts.Min();

        // Allow some variation but rows should be consistent
        if (minCols < maxCols * 0.5)
            return false;

        // Check table isn't too large relative to page
        float tableHeight = rows.Last().Max(c => c.Y1) - rows.First().Min(c => c.Y0);
        float tableWidth = rows.Max(r => r.Max(c => c.X1)) - rows.Min(r => r.Min(c => c.X0));

        if (tableHeight > pageBounds.Height * 0.95f && tableWidth > pageBounds.Width * 0.95f)
            return false;

        return true;
    }
}
