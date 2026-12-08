using System.Windows;
using System.Windows.Media.Imaging;
using GlassFences.Models;

namespace GlassFences.Glass;

/// <summary>Renders the wallpaper of every monitor into a small image, then blurs and saturates it.</summary>
internal static class WallpaperBackdropBuilder
{
    /// <summary>Blur strength (gaussian standard deviation) in device independent pixels.</summary>
    public const double BlurSigmaDip = 32;

    /// <summary>Colour boost applied after the blur, as Apple does, so that the glass does not look washed out.</summary>
    public const double SaturationFactor = 1.7;

    /// <summary>
    /// Resolution of the backdrop compared with the screen. The image is blurred far beyond one pixel at this scale,
    /// so a quarter of the resolution is invisible and keeps the memory use low (about 2 MB for two full HD screens).
    /// </summary>
    private const double PreferredScale = 0.25;

    private const int MaximumSide = 2048;

    /// <summary>Builds the backdrop. Safe to call from a background thread.</summary>
    /// <param name="info">Wallpaper of each monitor.</param>
    /// <param name="virtualBounds">Area to cover, usually the union of every monitor.</param>
    /// <param name="dpiScale">DPI scale used to convert <see cref="BlurSigmaDip"/> to pixels.</param>
    public static WallpaperBackdrop Build(WallpaperInfo info, PixelRect virtualBounds, double dpiScale)
    {
        double scale = Math.Min(PreferredScale, (double)MaximumSide / Math.Max(1, Math.Max(virtualBounds.Width, virtualBounds.Height)));
        var image = new BgraImage(
            Math.Max(1, (int)Math.Ceiling(virtualBounds.Width * scale)),
            Math.Max(1, (int)Math.Ceiling(virtualBounds.Height * scale)));
        ImageFilters.Fill(image, new PixelRect(0, 0, image.Width, image.Height), info.BackgroundColor);

        var spanArea = info.Monitors.Select(monitor => monitor.Bounds).DefaultIfEmpty(virtualBounds).Aggregate((first, second) => first.Union(second));
        var decodedImages = new Dictionary<(string Path, int Width), BgraImage>();

        foreach (var monitor in info.Monitors)
        {
            if (monitor.ImagePath is null || !TryReadImageSize(monitor.ImagePath, out int imageWidth, out int imageHeight))
            {
                continue;
            }

            var clip = ToImagePixels(ToImageRect(monitor.Bounds, virtualBounds, scale));
            var area = info.Fit == WallpaperFit.Span ? spanArea : monitor.Bounds;
            var imageRect = ToImageRect(WallpaperPlacement.GetImageRect(area, imageWidth, imageHeight, info.Fit), virtualBounds, scale);
            int decodeWidth = Math.Max(1, (int)Math.Ceiling(imageRect.Width));
            if (!decodedImages.TryGetValue((monitor.ImagePath, decodeWidth), out var decoded))
            {
                decoded = Decode(monitor.ImagePath, decodeWidth);
                decodedImages[(monitor.ImagePath, decodeWidth)] = decoded;
            }

            if (info.Fit == WallpaperFit.Tile)
            {
                // At least one backdrop pixel per tile, so that tiny patterns cannot make this loop endless.
                double tileWidth = Math.Max(1, imageRect.Width);
                double tileHeight = Math.Max(1, imageRect.Height);
                for (double y = imageRect.Y; y < clip.Bottom; y += tileHeight)
                {
                    for (double x = imageRect.X; x < clip.Right; x += tileWidth)
                    {
                        ImageFilters.DrawScaled(image, clip, decoded, new Rect(x, y, tileWidth, tileHeight));
                    }
                }
            }
            else
            {
                ImageFilters.DrawScaled(image, clip, decoded, imageRect);
            }
        }

        ImageFilters.BoxBlur(image, Math.Max(1, (int)Math.Round(BlurSigmaDip * dpiScale * scale)));
        ImageFilters.Saturate(image, SaturationFactor);
        return new WallpaperBackdrop(image, virtualBounds, scale);
    }

    private static Rect ToImageRect(PixelRect screenRect, PixelRect virtualBounds, double scale) => new(
        (screenRect.X - virtualBounds.X) * scale,
        (screenRect.Y - virtualBounds.Y) * scale,
        screenRect.Width * scale,
        screenRect.Height * scale);

    private static PixelRect ToImagePixels(Rect rect) => PixelRect.FromEdges(
        (int)Math.Round(rect.X), (int)Math.Round(rect.Y), (int)Math.Round(rect.Right), (int)Math.Round(rect.Bottom));

    private static bool TryReadImageSize(string path, out int width, out int height)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
            width = decoder.Frames[0].PixelWidth;
            height = decoder.Frames[0].PixelHeight;
            return width > 0 && height > 0;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException or FileFormatException or InvalidOperationException)
        {
            width = 0;
            height = 0;
            return false;
        }
    }

    /// <summary>Decodes the image directly at the reduced width: decoders such as JPEG skip most of the work.</summary>
    private static BgraImage Decode(string path, int width)
    {
        using var stream = File.OpenRead(path);
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        bitmap.DecodePixelWidth = width;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        bitmap.Freeze();
        return BgraImage.FromBitmapSource(bitmap);
    }
}
