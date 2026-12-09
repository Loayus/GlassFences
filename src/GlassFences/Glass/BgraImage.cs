using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GlassFences.Glass;

/// <summary>A mutable 32 bits per pixel image (blue, green, red, alpha byte order) for CPU-side processing.</summary>
internal sealed class BgraImage
{
    public BgraImage(int width, int height)
        : this(width, height, new byte[checked(width * height * 4)])
    {
    }

    private BgraImage(int width, int height, byte[] pixels)
    {
        Width = width;
        Height = height;
        Pixels = pixels;
    }

    public int Width { get; }

    public int Height { get; }

    /// <summary>Raw pixels, row after row, without padding.</summary>
    public byte[] Pixels { get; }

    public int Stride => Width * 4;

    /// <summary>Copies any WPF bitmap, converting it to the Bgra32 format first if needed.</summary>
    public static BgraImage FromBitmapSource(BitmapSource source)
    {
        if (source.Format != PixelFormats.Bgra32)
        {
            source = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        }

        var image = new BgraImage(source.PixelWidth, source.PixelHeight);
        source.CopyPixels(image.Pixels, image.Stride, 0);
        return image;
    }

    /// <summary>Returns the colour of a pixel.</summary>
    public Color GetPixel(int x, int y)
    {
        int offset = y * Stride + x * 4;
        return Color.FromArgb(Pixels[offset + 3], Pixels[offset + 2], Pixels[offset + 1], Pixels[offset]);
    }

    /// <summary>Creates a frozen 96 DPI bitmap, usable from any thread, whose size in DIPs equals its size in pixels.</summary>
    public BitmapSource ToBitmapSource()
    {
        var bitmap = BitmapSource.Create(Width, Height, 96, 96, PixelFormats.Bgra32, null, Pixels, Stride);
        bitmap.Freeze();
        return bitmap;
    }
}
