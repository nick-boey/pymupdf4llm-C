namespace PyMuPdf4LLM.Models;

/// <summary>
/// Represents a bounding box with coordinates (x0, y0, x1, y1).
/// </summary>
public readonly struct BBox : IEquatable<BBox>
{
    /// <summary>Left x coordinate.</summary>
    public float X0 { get; }

    /// <summary>Top y coordinate.</summary>
    public float Y0 { get; }

    /// <summary>Right x coordinate.</summary>
    public float X1 { get; }

    /// <summary>Bottom y coordinate.</summary>
    public float Y1 { get; }

    /// <summary>
    /// Creates a new bounding box.
    /// </summary>
    public BBox(float x0, float y0, float x1, float y1)
    {
        X0 = x0;
        Y0 = y0;
        X1 = x1;
        Y1 = y1;
    }

    /// <summary>
    /// Gets the width of the bounding box.
    /// </summary>
    public float Width => X1 - X0;

    /// <summary>
    /// Gets the height of the bounding box.
    /// </summary>
    public float Height => Y1 - Y0;

    /// <summary>
    /// Returns true if this bounding box is empty (has zero or negative area).
    /// </summary>
    public bool IsEmpty => Width <= 0 || Height <= 0;

    /// <summary>
    /// An empty bounding box.
    /// </summary>
    public static readonly BBox Empty = new(0, 0, 0, 0);

    /// <summary>
    /// Returns the intersection of this bounding box with another.
    /// </summary>
    public BBox Intersect(BBox other)
    {
        float x0 = Math.Max(X0, other.X0);
        float y0 = Math.Max(Y0, other.Y0);
        float x1 = Math.Min(X1, other.X1);
        float y1 = Math.Min(Y1, other.Y1);

        if (x0 >= x1 || y0 >= y1)
            return Empty;

        return new BBox(x0, y0, x1, y1);
    }

    /// <summary>
    /// Returns the union of this bounding box with another.
    /// </summary>
    public BBox Union(BBox other)
    {
        if (IsEmpty) return other;
        if (other.IsEmpty) return this;

        return new BBox(
            Math.Min(X0, other.X0),
            Math.Min(Y0, other.Y0),
            Math.Max(X1, other.X1),
            Math.Max(Y1, other.Y1)
        );
    }

    /// <summary>
    /// Returns true if this bounding box contains the given point.
    /// </summary>
    public bool Contains(float x, float y)
    {
        return x >= X0 && x <= X1 && y >= Y0 && y <= Y1;
    }

    /// <summary>
    /// Returns true if this bounding box intersects with another.
    /// </summary>
    public bool Intersects(BBox other)
    {
        return !Intersect(other).IsEmpty;
    }

    /// <summary>
    /// Converts to a float array [x0, y0, x1, y1] for JSON serialization.
    /// </summary>
    public float[] ToArray() => new[] { X0, Y0, X1, Y1 };

    /// <summary>
    /// Creates a BBox from a float array.
    /// </summary>
    public static BBox FromArray(float[] arr)
    {
        if (arr == null || arr.Length < 4)
            throw new ArgumentException("Array must have at least 4 elements", nameof(arr));
        return new BBox(arr[0], arr[1], arr[2], arr[3]);
    }

    public bool Equals(BBox other)
    {
        const float tolerance = 0.001f;
        return Math.Abs(X0 - other.X0) < tolerance &&
               Math.Abs(Y0 - other.Y0) < tolerance &&
               Math.Abs(X1 - other.X1) < tolerance &&
               Math.Abs(Y1 - other.Y1) < tolerance;
    }

    public override bool Equals(object? obj)
    {
        return obj is BBox other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(X0, Y0, X1, Y1);
    }

    public static bool operator ==(BBox left, BBox right) => left.Equals(right);
    public static bool operator !=(BBox left, BBox right) => !left.Equals(right);

    public override string ToString() => $"BBox({X0:F2}, {Y0:F2}, {X1:F2}, {Y1:F2})";
}
