using System.Globalization;
using System.Text;
using System.Windows.Media;
using GlassFences.Models;

namespace GlassFences.Glass;

/// <summary>Wallpaper shown on one monitor.</summary>
/// <param name="Bounds">Monitor bounds in physical screen pixels.</param>
/// <param name="ImagePath">Image file, or null for a solid colour background.</param>
internal sealed record MonitorWallpaper(PixelRect Bounds, string? ImagePath);

/// <summary>Everything needed to redraw the desktop background.</summary>
internal sealed record WallpaperInfo(IReadOnlyList<MonitorWallpaper> Monitors, WallpaperFit Fit, Color BackgroundColor)
{
    /// <summary>
    /// Returns a string that changes whenever the rendered background would change, including when a slideshow
    /// rewrites the same file.
    /// </summary>
    public string GetSignature()
    {
        var builder = new StringBuilder();
        builder.Append(CultureInfo.InvariantCulture, $"{Fit}|{BackgroundColor}");
        foreach (var monitor in Monitors)
        {
            builder.Append(CultureInfo.InvariantCulture, $"|{monitor.Bounds}|{monitor.ImagePath}");
            if (monitor.ImagePath is not null)
            {
                builder.Append(CultureInfo.InvariantCulture, $"@{File.GetLastWriteTimeUtc(monitor.ImagePath).Ticks}");
            }
        }

        return builder.ToString();
    }
}
