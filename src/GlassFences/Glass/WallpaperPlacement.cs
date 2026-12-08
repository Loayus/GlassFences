using GlassFences.Models;

namespace GlassFences.Glass;

/// <summary>Reproduces where Windows draws the wallpaper image for each placement mode.</summary>
internal static class WallpaperPlacement
{
    /// <summary>
    /// Returns the rectangle covered by the image for <paramref name="area"/> (a monitor, or every monitor for
    /// <see cref="WallpaperFit.Span"/>). For <see cref="WallpaperFit.Tile"/> it returns the first tile.
    /// The result may extend beyond the area; drawing must be clipped to it.
    /// </summary>
    public static PixelRect GetImageRect(PixelRect area, int imageWidth, int imageHeight, WallpaperFit fit)
    {
        if (imageWidth <= 0 || imageHeight <= 0)
        {
            return area;
        }

        switch (fit)
        {
            case WallpaperFit.Stretch:
                return area;

            case WallpaperFit.Tile:
                return new PixelRect(area.X, area.Y, imageWidth, imageHeight);

            case WallpaperFit.Center:
                return Centered(area, imageWidth, imageHeight);

            case WallpaperFit.Fit:
                double fitScale = Math.Min((double)area.Width / imageWidth, (double)area.Height / imageHeight);
                return Centered(area, (int)Math.Round(imageWidth * fitScale), (int)Math.Round(imageHeight * fitScale));

            default:
                double fillScale = Math.Max((double)area.Width / imageWidth, (double)area.Height / imageHeight);
                return Centered(area, (int)Math.Round(imageWidth * fillScale), (int)Math.Round(imageHeight * fillScale));
        }
    }

    private static PixelRect Centered(PixelRect area, int width, int height) =>
        new(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2, width, height);
}
