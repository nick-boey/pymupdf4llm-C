using PyMuPdf4LLM.Models;

namespace PyMuPdf4LLM.Tables;

/// <summary>
/// Represents a horizontal or vertical edge (line segment) for table detection.
/// </summary>
public readonly struct Edge : IEquatable<Edge>
{
    /// <summary>Start x coordinate.</summary>
    public float X0 { get; }

    /// <summary>Start y coordinate.</summary>
    public float Y0 { get; }

    /// <summary>End x coordinate.</summary>
    public float X1 { get; }

    /// <summary>End y coordinate.</summary>
    public float Y1 { get; }

    /// <summary>Edge orientation ('h' for horizontal, 'v' for vertical).</summary>
    public char Orientation { get; }

    public Edge(float x0, float y0, float x1, float y1, char orientation)
    {
        X0 = x0;
        Y0 = y0;
        X1 = x1;
        Y1 = y1;
        Orientation = orientation;
    }

    /// <summary>
    /// Creates a horizontal edge.
    /// </summary>
    public static Edge Horizontal(float x0, float y, float x1) =>
        new(Math.Min(x0, x1), y, Math.Max(x0, x1), y, 'h');

    /// <summary>
    /// Creates a vertical edge.
    /// </summary>
    public static Edge Vertical(float x, float y0, float y1) =>
        new(x, Math.Min(y0, y1), x, Math.Max(y0, y1), 'v');

    /// <summary>
    /// Gets the length of the edge.
    /// </summary>
    public float Length => Orientation == 'h' ? Math.Abs(X1 - X0) : Math.Abs(Y1 - Y0);

    /// <summary>
    /// Gets the position value (y for horizontal, x for vertical).
    /// </summary>
    public float Position => Orientation == 'h' ? Y0 : X0;

    /// <summary>
    /// Gets the start of the range (x0 for horizontal, y0 for vertical).
    /// </summary>
    public float RangeStart => Orientation == 'h' ? X0 : Y0;

    /// <summary>
    /// Gets the end of the range (x1 for horizontal, y1 for vertical).
    /// </summary>
    public float RangeEnd => Orientation == 'h' ? X1 : Y1;

    /// <summary>
    /// Returns the bounding box of this edge.
    /// </summary>
    public BBox ToBBox() => new(X0, Y0, X1, Y1);

    public bool Equals(Edge other)
    {
        const float tolerance = 0.01f;
        return Orientation == other.Orientation &&
               Math.Abs(X0 - other.X0) < tolerance &&
               Math.Abs(Y0 - other.Y0) < tolerance &&
               Math.Abs(X1 - other.X1) < tolerance &&
               Math.Abs(Y1 - other.Y1) < tolerance;
    }

    public override bool Equals(object? obj) => obj is Edge other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(X0, Y0, X1, Y1, Orientation);

    public static bool operator ==(Edge left, Edge right) => left.Equals(right);
    public static bool operator !=(Edge left, Edge right) => !left.Equals(right);

    public override string ToString() =>
        $"Edge({Orientation}, {X0:F1},{Y0:F1} -> {X1:F1},{Y1:F1}, len={Length:F1})";
}
