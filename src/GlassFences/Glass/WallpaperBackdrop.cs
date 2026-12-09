using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GlassFences.Models;

namespace GlassFences.Glass;

/// <summary>
/// Frosted copy of the whole virtual screen background, at a reduced resolution. Fences paint the part that lies
/// behind them, which gives the look of a backdrop blur without any per-frame cost.
/// </summary>
internal sealed class WallpaperBackdrop
{
    private readonly BgraImage _pixels;

    public WallpaperBackdrop(BgraImage pixels, PixelRect virtualBounds, double scale)
    {
        _pixels = pixels;
        VirtualBounds = virtualBounds;
        Scale = scale;
        Image = pixels.ToBitmapSource();
    }

    /// <summary>The frosted image; one image pixel covers 1 / <see cref="Scale"/> screen pixels.</summary>
    public BitmapSource Image { get; }

    /// <summary>Screen area covered by the image, in physical pixels.</summary>
    public PixelRect VirtualBounds { get; }

    /// <summary>Image pixels per screen pixel.</summary>
    public double Scale { get; }

    /// <summary>Returns the part of <see cref="Image"/> behind <paramref name="screenRect"/>, in image pixels.</summary>
    public Rect GetViewbox(PixelRect screenRect) => new(
        (screenRect.X - VirtualBounds.X) * Scale,
        (screenRect.Y - VirtualBounds.Y) * Scale,
        Math.Max(1, screenRect.Width * Scale),
        Math.Max(1, screenRect.Height * Scale));

    /// <summary>Returns the average colour behind <paramref name="screenRect"/>, or null when it is off screen.</summary>
    public Color? GetAverageColor(PixelRect screenRect)
    {
        var viewbox = GetViewbox(screenRect);
        var region = PixelRect.FromEdges(
            (int)Math.Floor(viewbox.X), (int)Math.Floor(viewbox.Y),
            (int)Math.Ceiling(viewbox.Right), (int)Math.Ceiling(viewbox.Bottom));
        return ImageFilters.GetAverageColor(_pixels, region);
    }
}
