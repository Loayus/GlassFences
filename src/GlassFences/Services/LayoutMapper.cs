using GlassFences.Models;

namespace GlassFences.Services;

/// <summary>
/// Derives a fence layout for a screen configuration that has none yet, from the layout of another configuration:
/// each fence keeps its monitor when it still exists, and its relative place and its size in DIPs otherwise.
/// </summary>
internal static class LayoutMapper
{
    /// <summary>Share of a fence that must lie on a work area for it to count as visible.</summary>
    private const double MinimumVisibleShare = 0.3;

    /// <summary>
    /// Picks the layout to derive a new one from: the layout of <paramref name="preferredKey"/> when it exists,
    /// otherwise the one holding the most fences. Returns null when there is no layout at all, as before the first fence.
    /// </summary>
    public static KeyValuePair<string, ScreenLayout>? SelectSource(IReadOnlyDictionary<string, ScreenLayout> layouts, string? preferredKey)
    {
        if (preferredKey is not null && layouts.TryGetValue(preferredKey, out var preferred))
        {
            return new KeyValuePair<string, ScreenLayout>(preferredKey, preferred);
        }

        // MaxBy throws on an empty sequence of structs instead of returning null.
        return layouts.Count == 0 ? null : layouts.MaxBy(pair => pair.Value.FenceBounds.Count);
    }

    /// <summary>Maps every fence of <paramref name="sourceBounds"/> from one monitor set to another.</summary>
    public static Dictionary<Guid, PixelRect> Map(
        IReadOnlyDictionary<Guid, PixelRect> sourceBounds,
        IReadOnlyList<MonitorDescriptor> sourceMonitors,
        IReadOnlyList<MonitorDescriptor> targetMonitors)
    {
        var result = new Dictionary<Guid, PixelRect>();
        if (targetMonitors.Count == 0)
        {
            return result;
        }

        foreach (var (fenceId, bounds) in sourceBounds)
        {
            result[fenceId] = sourceMonitors.Count == 0
                ? EnsureVisible(bounds, targetMonitors)
                : MapRect(bounds, sourceMonitors, targetMonitors);
        }

        return result;
    }

    /// <summary>
    /// Returns <paramref name="bounds"/> unchanged when enough of it lies on a work area, otherwise moves it (and
    /// shrinks it if needed) into the work area of the nearest monitor.
    /// </summary>
    public static PixelRect EnsureVisible(PixelRect bounds, IReadOnlyList<MonitorDescriptor> monitors)
    {
        if (monitors.Count == 0 || bounds.IsEmpty)
        {
            return bounds;
        }

        long area = (long)bounds.Width * bounds.Height;
        long visibleArea = monitors.Sum(monitor => monitor.WorkArea.IntersectionArea(bounds));
        if (visibleArea >= area * MinimumVisibleShare)
        {
            return bounds;
        }

        return bounds.ClampInto(FindNearest(monitors, bounds.CenterX, bounds.CenterY).WorkArea);
    }

    private static PixelRect MapRect(PixelRect bounds, IReadOnlyList<MonitorDescriptor> sourceMonitors, IReadOnlyList<MonitorDescriptor> targetMonitors)
    {
        var source = sourceMonitors.MaxBy(monitor => monitor.Bounds.IntersectionArea(bounds)) is { } overlapping
                     && overlapping.Bounds.IntersectionArea(bounds) > 0
            ? overlapping
            : FindNearest(sourceMonitors, bounds.CenterX, bounds.CenterY);
        var target = FindCounterpart(source, sourceMonitors, targetMonitors);

        if (source.Bounds == target.Bounds && Math.Abs(source.DpiScale - target.DpiScale) < 0.001)
        {
            return EnsureVisible(bounds.ClampInto(target.WorkArea), targetMonitors);
        }

        // Keep the size in DIPs and the relative position of the centre on the monitor.
        double dpiRatio = target.DpiScale / source.DpiScale;
        int width = (int)Math.Round(bounds.Width * dpiRatio);
        int height = (int)Math.Round(bounds.Height * dpiRatio);
        double relativeX = (bounds.CenterX - source.Bounds.X) / (double)source.Bounds.Width;
        double relativeY = (bounds.CenterY - source.Bounds.Y) / (double)source.Bounds.Height;
        int centerX = target.Bounds.X + (int)Math.Round(relativeX * target.Bounds.Width);
        int centerY = target.Bounds.Y + (int)Math.Round(relativeY * target.Bounds.Height);
        return new PixelRect(centerX - width / 2, centerY - height / 2, width, height).ClampInto(target.WorkArea);
    }

    /// <summary>
    /// The same monitor when its bounds did not change, the primary for the primary, otherwise the monitor at the
    /// same relative place in the arrangement (left stays left, right stays right).
    /// </summary>
    private static MonitorDescriptor FindCounterpart(
        MonitorDescriptor source, IReadOnlyList<MonitorDescriptor> sourceMonitors, IReadOnlyList<MonitorDescriptor> targetMonitors)
    {
        if (targetMonitors.FirstOrDefault(monitor => monitor.Bounds == source.Bounds) is { } same)
        {
            return same;
        }

        if (source.IsPrimary && targetMonitors.FirstOrDefault(monitor => monitor.IsPrimary) is { } primary)
        {
            return primary;
        }

        var sourceArea = Union(sourceMonitors);
        var targetArea = Union(targetMonitors);
        double relativeX = (source.Bounds.CenterX - sourceArea.X) / (double)sourceArea.Width;
        double relativeY = (source.Bounds.CenterY - sourceArea.Y) / (double)sourceArea.Height;
        int x = targetArea.X + (int)Math.Round(relativeX * targetArea.Width);
        int y = targetArea.Y + (int)Math.Round(relativeY * targetArea.Height);
        return targetMonitors.FirstOrDefault(monitor => monitor.Bounds.Contains(x, y)) ?? FindNearest(targetMonitors, x, y);
    }

    private static MonitorDescriptor FindNearest(IReadOnlyList<MonitorDescriptor> monitors, int x, int y) =>
        monitors.MinBy(monitor =>
        {
            long dx = Math.Max(0, Math.Max(monitor.Bounds.X - x, x - monitor.Bounds.Right));
            long dy = Math.Max(0, Math.Max(monitor.Bounds.Y - y, y - monitor.Bounds.Bottom));
            return dx * dx + dy * dy;
        })!;

    private static PixelRect Union(IReadOnlyList<MonitorDescriptor> monitors) =>
        monitors.Select(monitor => monitor.Bounds).Aggregate((first, second) => first.Union(second));
}
