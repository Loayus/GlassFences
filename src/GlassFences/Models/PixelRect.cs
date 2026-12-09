using System.Text.Json.Serialization;

namespace GlassFences.Models;

/// <summary>An axis-aligned rectangle expressed in physical screen pixels.</summary>
public readonly record struct PixelRect(int X, int Y, int Width, int Height)
{
    [JsonIgnore]
    public int Right => X + Width;

    [JsonIgnore]
    public int Bottom => Y + Height;

    [JsonIgnore]
    public int CenterX => X + Width / 2;

    [JsonIgnore]
    public int CenterY => Y + Height / 2;

    [JsonIgnore]
    public bool IsEmpty => Width <= 0 || Height <= 0;

    /// <summary>Builds a rectangle from its four edges.</summary>
    public static PixelRect FromEdges(int left, int top, int right, int bottom) =>
        new(left, top, right - left, bottom - top);

    /// <summary>Returns true when the point lies inside the rectangle (right and bottom edges excluded).</summary>
    public bool Contains(int x, int y) => x >= X && x < Right && y >= Y && y < Bottom;

    /// <summary>Returns a copy grown by <paramref name="dx"/> on the left and right and <paramref name="dy"/> on the top and bottom.</summary>
    public PixelRect Inflate(int dx, int dy) => new(X - dx, Y - dy, Width + 2 * dx, Height + 2 * dy);

    /// <summary>Returns a copy moved by the given offset.</summary>
    public PixelRect Offset(int dx, int dy) => this with { X = X + dx, Y = Y + dy };

    /// <summary>Returns the area shared with <paramref name="other"/>, zero when they do not overlap.</summary>
    public long IntersectionArea(PixelRect other)
    {
        long width = Math.Min(Right, other.Right) - Math.Max(X, other.X);
        long height = Math.Min(Bottom, other.Bottom) - Math.Max(Y, other.Y);
        return width > 0 && height > 0 ? width * height : 0;
    }

    /// <summary>Returns the overlapping part of both rectangles, or an empty rectangle when they do not overlap.</summary>
    public PixelRect Intersect(PixelRect other)
    {
        var intersection = FromEdges(Math.Max(X, other.X), Math.Max(Y, other.Y), Math.Min(Right, other.Right), Math.Min(Bottom, other.Bottom));
        return intersection.IsEmpty ? default : intersection;
    }

    /// <summary>Returns the smallest rectangle that contains both rectangles.</summary>
    public PixelRect Union(PixelRect other) =>
        FromEdges(Math.Min(X, other.X), Math.Min(Y, other.Y), Math.Max(Right, other.Right), Math.Max(Bottom, other.Bottom));

    /// <summary>
    /// Returns a copy moved (and shrunk only if needed) so that it fits entirely inside <paramref name="bounds"/>.
    /// </summary>
    public PixelRect ClampInto(PixelRect bounds)
    {
        int width = Math.Min(Width, bounds.Width);
        int height = Math.Min(Height, bounds.Height);
        int x = Math.Clamp(X, bounds.X, bounds.Right - width);
        int y = Math.Clamp(Y, bounds.Y, bounds.Bottom - height);
        return new PixelRect(x, y, width, height);
    }
}
