using GlassFences.Models;

namespace GlassFences.Services;

/// <summary>Edges dragged during a resize.</summary>
[Flags]
internal enum ResizeEdges
{
    None = 0,
    Left = 1,
    Top = 2,
    Right = 4,
    Bottom = 8,
}

/// <summary>Distances used by <see cref="SnapEngine"/>, all in physical pixels.</summary>
/// <param name="Threshold">Maximum distance at which an edge is attracted by another edge.</param>
/// <param name="GridSize">Grid step used when no edge is close enough; 0 disables the grid.</param>
/// <param name="Gap">Spacing kept between neighbouring fences and from the screen edges.</param>
internal readonly record struct SnapOptions(int Threshold, int GridSize, int Gap);

/// <summary>
/// Magnetism for fences: edges are attracted by the screen work area and by the edges of the other fences
/// (aligned or side by side with a gap); otherwise the position falls on a grid.
/// </summary>
internal static class SnapEngine
{
    /// <summary>Returns <paramref name="proposed"/> moved (never resized) to the closest snap position.</summary>
    public static PixelRect SnapMove(
        PixelRect proposed, IReadOnlyList<PixelRect> others, IReadOnlyList<PixelRect> workAreas, SnapOptions options)
    {
        var area = PickWorkArea(proposed, workAreas);

        int dx = FindOffset(
            proposed.X, HorizontalLeftCandidates(proposed, others, area, options),
            proposed.Right, HorizontalRightCandidates(proposed, others, area, options),
            area.X, options);
        int dy = FindOffset(
            proposed.Y, VerticalTopCandidates(proposed, others, area, options),
            proposed.Bottom, VerticalBottomCandidates(proposed, others, area, options),
            area.Y, options);

        return proposed.Offset(dx, dy);
    }

    /// <summary>Snaps only the dragged <paramref name="edges"/> and enforces the minimum size.</summary>
    public static PixelRect SnapResize(
        PixelRect proposed, ResizeEdges edges, IReadOnlyList<PixelRect> others, IReadOnlyList<PixelRect> workAreas,
        SnapOptions options, int minWidth, int minHeight)
    {
        var area = PickWorkArea(proposed, workAreas);
        int left = proposed.X;
        int top = proposed.Y;
        int right = proposed.Right;
        int bottom = proposed.Bottom;

        if (edges.HasFlag(ResizeEdges.Left))
        {
            left = SnapEdge(left, HorizontalLeftCandidates(proposed, others, area, options), area.X, options);
        }

        if (edges.HasFlag(ResizeEdges.Right))
        {
            right = SnapEdge(right, HorizontalRightCandidates(proposed, others, area, options), area.X, options);
        }

        if (edges.HasFlag(ResizeEdges.Top))
        {
            top = SnapEdge(top, VerticalTopCandidates(proposed, others, area, options), area.Y, options);
        }

        if (edges.HasFlag(ResizeEdges.Bottom))
        {
            bottom = SnapEdge(bottom, VerticalBottomCandidates(proposed, others, area, options), area.Y, options);
        }

        if (right - left < minWidth)
        {
            if (edges.HasFlag(ResizeEdges.Left))
            {
                left = right - minWidth;
            }
            else
            {
                right = left + minWidth;
            }
        }

        if (bottom - top < minHeight)
        {
            if (edges.HasFlag(ResizeEdges.Top))
            {
                top = bottom - minHeight;
            }
            else
            {
                bottom = top + minHeight;
            }
        }

        return PixelRect.FromEdges(left, top, right, bottom);
    }

    private static PixelRect PickWorkArea(PixelRect rect, IReadOnlyList<PixelRect> workAreas)
    {
        if (workAreas.Count == 0)
        {
            return rect;
        }

        return workAreas.MaxBy(area => area.IntersectionArea(rect));
    }

    /// <summary>
    /// Picks the smallest move that brings either edge onto a candidate; falls back to the grid for the first edge.
    /// </summary>
    private static int FindOffset(
        int firstEdge, IEnumerable<int> firstCandidates, int secondEdge, IEnumerable<int> secondCandidates,
        int gridOrigin, SnapOptions options)
    {
        int? best = null;
        foreach (int delta in firstCandidates.Select(candidate => candidate - firstEdge)
                     .Concat(secondCandidates.Select(candidate => candidate - secondEdge)))
        {
            if (Math.Abs(delta) <= options.Threshold && (best is null || Math.Abs(delta) < Math.Abs(best.Value)))
            {
                best = delta;
            }
        }

        return best ?? SnapToGrid(firstEdge, gridOrigin, options.GridSize) - firstEdge;
    }

    private static int SnapEdge(int edge, IEnumerable<int> candidates, int gridOrigin, SnapOptions options)
    {
        int? best = null;
        foreach (int candidate in candidates)
        {
            int distance = Math.Abs(candidate - edge);
            if (distance <= options.Threshold && (best is null || distance < Math.Abs(best.Value - edge)))
            {
                best = candidate;
            }
        }

        return best ?? SnapToGrid(edge, gridOrigin, options.GridSize);
    }

    private static int SnapToGrid(int value, int origin, int gridSize)
    {
        if (gridSize <= 1)
        {
            return value;
        }

        return origin + (int)Math.Round((value - origin) / (double)gridSize, MidpointRounding.AwayFromZero) * gridSize;
    }

    private static IEnumerable<int> HorizontalLeftCandidates(PixelRect rect, IReadOnlyList<PixelRect> others, PixelRect area, SnapOptions options)
    {
        yield return area.X + options.Gap;
        foreach (var other in others)
        {
            yield return other.X;
            if (OverlapsVertically(rect, other, options))
            {
                yield return other.Right + options.Gap;
            }
        }
    }

    private static IEnumerable<int> HorizontalRightCandidates(PixelRect rect, IReadOnlyList<PixelRect> others, PixelRect area, SnapOptions options)
    {
        yield return area.Right - options.Gap;
        foreach (var other in others)
        {
            yield return other.Right;
            if (OverlapsVertically(rect, other, options))
            {
                yield return other.X - options.Gap;
            }
        }
    }

    private static IEnumerable<int> VerticalTopCandidates(PixelRect rect, IReadOnlyList<PixelRect> others, PixelRect area, SnapOptions options)
    {
        yield return area.Y + options.Gap;
        foreach (var other in others)
        {
            yield return other.Y;
            if (OverlapsHorizontally(rect, other, options))
            {
                yield return other.Bottom + options.Gap;
            }
        }
    }

    private static IEnumerable<int> VerticalBottomCandidates(PixelRect rect, IReadOnlyList<PixelRect> others, PixelRect area, SnapOptions options)
    {
        yield return area.Bottom - options.Gap;
        foreach (var other in others)
        {
            yield return other.Bottom;
            if (OverlapsHorizontally(rect, other, options))
            {
                yield return other.Y - options.Gap;
            }
        }
    }

    // Side-by-side snapping only makes sense for fences that face each other.
    private static bool OverlapsVertically(PixelRect a, PixelRect b, SnapOptions options) =>
        a.Y < b.Bottom + options.Threshold && b.Y < a.Bottom + options.Threshold;

    private static bool OverlapsHorizontally(PixelRect a, PixelRect b, SnapOptions options) =>
        a.X < b.Right + options.Threshold && b.X < a.Right + options.Threshold;
}
