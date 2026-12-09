using System.Runtime.InteropServices;
using System.Windows.Media;
using GlassFences.Interop;
using GlassFences.Models;
using GlassFences.Services;
using Microsoft.Win32;

namespace GlassFences.Glass;

/// <summary>Reads the current wallpaper configuration from the shell, with a registry based fallback.</summary>
internal static class WallpaperInfoReader
{
    private const string DesktopKeyPath = @"Control Panel\Desktop";
    private const string ColorsKeyPath = @"Control Panel\Colors";

    /// <summary>Returns the wallpaper of every active monitor.</summary>
    public static WallpaperInfo Read()
    {
        try
        {
            return ReadFromShell();
        }
        catch (Exception exception) when (exception is COMException or InvalidCastException)
        {
            // The shell object is unavailable while Explorer restarts: describe the primary wallpaper instead.
            ErrorLog.Write("Reading the wallpaper from the shell", exception);
            return ReadFromRegistry();
        }
    }

    private static WallpaperInfo ReadFromShell()
    {
        var wallpaper = (IDesktopWallpaper)new DesktopWallpaperClass();
        try
        {
            string? fallbackPath = GetTranscodedWallpaperPath();
            var monitors = new List<MonitorWallpaper>();
            uint count = wallpaper.GetMonitorDevicePathCount();
            for (uint index = 0; index < count; index++)
            {
                string monitorId = wallpaper.GetMonitorDevicePathAt(index);
                var rect = wallpaper.GetMonitorRECT(monitorId);
                var bounds = PixelRect.FromEdges(rect.Left, rect.Top, rect.Right, rect.Bottom);
                if (bounds.IsEmpty)
                {
                    // Monitors that are known but not attached report an empty rectangle.
                    continue;
                }

                string? path = wallpaper.GetWallpaper(monitorId);
                monitors.Add(new MonitorWallpaper(bounds, ResolveImagePath(path, fallbackPath)));
            }

            return new WallpaperInfo(monitors, ToFit(wallpaper.GetPosition()), FromColorRef(wallpaper.GetBackgroundColor()));
        }
        finally
        {
            Marshal.ReleaseComObject(wallpaper);
        }
    }

    private static WallpaperInfo ReadFromRegistry()
    {
        using var desktopKey = Registry.CurrentUser.OpenSubKey(DesktopKeyPath);
        string? path = ResolveImagePath(desktopKey?.GetValue("WallPaper") as string, GetTranscodedWallpaperPath());
        var fit = (desktopKey?.GetValue("WallpaperStyle") as string, desktopKey?.GetValue("TileWallpaper") as string) switch
        {
            (_, "1") => WallpaperFit.Tile,
            ("0", _) => WallpaperFit.Center,
            ("2", _) => WallpaperFit.Stretch,
            ("6", _) => WallpaperFit.Fit,
            ("22", _) => WallpaperFit.Span,
            _ => WallpaperFit.Fill,
        };

        var monitors = MonitorService.GetMonitors().Select(monitor => new MonitorWallpaper(monitor.Bounds, path)).ToList();
        return new WallpaperInfo(monitors, fit, ReadRegistryBackgroundColor());
    }

    /// <summary>
    /// Keeps <paramref name="path"/> when the file exists. Otherwise (Spotlight, removed file, solid colour) returns
    /// the copy Windows keeps of the image it displays, but only when the shell did report an image.
    /// </summary>
    private static string? ResolveImagePath(string? path, string? fallbackPath)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        return File.Exists(path) ? path : fallbackPath;
    }

    private static string? GetTranscodedWallpaperPath()
    {
        string path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Microsoft", "Windows", "Themes", "TranscodedWallpaper");
        return File.Exists(path) ? path : null;
    }

    private static Color ReadRegistryBackgroundColor()
    {
        using var colorsKey = Registry.CurrentUser.OpenSubKey(ColorsKeyPath);
        string[]? parts = (colorsKey?.GetValue("Background") as string)?.Split(' ');
        if (parts is { Length: 3 }
            && byte.TryParse(parts[0], out byte red)
            && byte.TryParse(parts[1], out byte green)
            && byte.TryParse(parts[2], out byte blue))
        {
            return Color.FromRgb(red, green, blue);
        }

        return Colors.Black;
    }

    private static WallpaperFit ToFit(int position) =>
        Enum.IsDefined(typeof(WallpaperFit), position) ? (WallpaperFit)position : WallpaperFit.Fill;

    /// <summary>Converts a Win32 COLORREF (0x00BBGGRR).</summary>
    private static Color FromColorRef(uint colorRef) =>
        Color.FromRgb((byte)(colorRef & 0xFF), (byte)((colorRef >> 8) & 0xFF), (byte)((colorRef >> 16) & 0xFF));
}
