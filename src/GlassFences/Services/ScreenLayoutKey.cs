using System.Globalization;
using GlassFences.Models;

namespace GlassFences.Services;

/// <summary>
/// Builds the identifier of a screen configuration. Two sessions with the same monitors, arrangement and DPI
/// produce the same key, so each configuration keeps its own fence layout.
/// </summary>
internal static class ScreenLayoutKey
{
    /// <summary>Returns a readable, order-independent key such as <c>2560x1440@0,0*1.5|1920x1080@2560,0*1</c>.</summary>
    public static string Compute(IEnumerable<MonitorDescriptor> monitors)
    {
        var parts = monitors
            .Select(monitor => string.Create(CultureInfo.InvariantCulture,
                $"{monitor.Bounds.Width}x{monitor.Bounds.Height}@{monitor.Bounds.X},{monitor.Bounds.Y}*{Math.Round(monitor.DpiScale, 2)}"))
            .OrderBy(part => part, StringComparer.Ordinal);
        return string.Join("|", parts);
    }

    /// <summary>
    /// Rebuilds the monitors described by a key. Work areas are not part of the key, so they equal the bounds;
    /// the primary monitor is the one at the origin, as Windows always places it there.
    /// </summary>
    public static IReadOnlyList<MonitorDescriptor> Parse(string key)
    {
        var monitors = new List<MonitorDescriptor>();
        foreach (string part in key.Split('|', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] sizeAndRest = part.Split('@');
            string[] positionAndDpi = sizeAndRest.Length == 2 ? sizeAndRest[1].Split('*') : [];
            string[] size = sizeAndRest[0].Split('x');
            string[] position = positionAndDpi.Length == 2 ? positionAndDpi[0].Split(',') : [];
            if (size.Length != 2 || position.Length != 2
                || !int.TryParse(size[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int width)
                || !int.TryParse(size[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int height)
                || !int.TryParse(position[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int x)
                || !int.TryParse(position[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int y)
                || !double.TryParse(positionAndDpi[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double dpiScale))
            {
                continue;
            }

            var bounds = new PixelRect(x, y, width, height);
            monitors.Add(new MonitorDescriptor(bounds, bounds, dpiScale, x == 0 && y == 0));
        }

        return monitors;
    }
}
