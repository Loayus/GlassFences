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
}
