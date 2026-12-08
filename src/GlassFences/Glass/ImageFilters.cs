using System.Windows;
using System.Windows.Media;
using GlassFences.Models;

namespace GlassFences.Glass;

/// <summary>Drawing and filtering primitives used to build the frosted wallpaper backdrop.</summary>
internal static class ImageFilters
{
    /// <summary>Fills <paramref name="region"/> (clipped to the image) with an opaque colour.</summary>
    public static void Fill(BgraImage image, PixelRect region, Color color)
    {
        region = region.Intersect(new PixelRect(0, 0, image.Width, image.Height));
        for (int y = region.Y; y < region.Bottom; y++)
        {
            int offset = y * image.Stride + region.X * 4;
            for (int x = 0; x < region.Width; x++, offset += 4)
            {
                image.Pixels[offset] = color.B;
                image.Pixels[offset + 1] = color.G;
                image.Pixels[offset + 2] = color.R;
                image.Pixels[offset + 3] = 255;
            }
        }
    }

    /// <summary>
    /// Draws <paramref name="source"/> stretched over <paramref name="destination"/>, only inside <paramref name="clip"/>.
    /// Nearest neighbour sampling is enough: the result is blurred heavily afterwards.
    /// </summary>
    public static void DrawScaled(BgraImage target, PixelRect clip, BgraImage source, Rect destination)
    {
        if (destination.Width <= 0 || destination.Height <= 0)
        {
            return;
        }

        var covered = PixelRect.FromEdges(
            (int)Math.Floor(destination.X), (int)Math.Floor(destination.Y),
            (int)Math.Ceiling(destination.Right), (int)Math.Ceiling(destination.Bottom));
        var region = covered.Intersect(clip).Intersect(new PixelRect(0, 0, target.Width, target.Height));
        double scaleX = source.Width / destination.Width;
        double scaleY = source.Height / destination.Height;

        for (int y = region.Y; y < region.Bottom; y++)
        {
            int sourceY = Math.Clamp((int)((y + 0.5 - destination.Y) * scaleY), 0, source.Height - 1);
            int targetOffset = y * target.Stride + region.X * 4;
            int sourceRow = sourceY * source.Stride;
            for (int x = region.X; x < region.Right; x++, targetOffset += 4)
            {
                int sourceX = Math.Clamp((int)((x + 0.5 - destination.X) * scaleX), 0, source.Width - 1);
                int sourceOffset = sourceRow + sourceX * 4;
                target.Pixels[targetOffset] = source.Pixels[sourceOffset];
                target.Pixels[targetOffset + 1] = source.Pixels[sourceOffset + 1];
                target.Pixels[targetOffset + 2] = source.Pixels[sourceOffset + 2];
                target.Pixels[targetOffset + 3] = 255;
            }
        }
    }

    /// <summary>
    /// Blurs the image in place. Three passes of a box blur of the given radius approximate a gaussian blur whose
    /// standard deviation is close to the radius. Edges are extended, so borders do not darken.
    /// </summary>
    public static void BoxBlur(BgraImage image, int radius, int passes = 3)
    {
        if (radius < 1 || image.Width == 0 || image.Height == 0)
        {
            return;
        }

        var buffer = new byte[image.Pixels.Length];
        for (int pass = 0; pass < passes; pass++)
        {
            BlurLines(image.Pixels, buffer, image.Width, image.Height, 4, image.Stride, radius);
            BlurLines(buffer, image.Pixels, image.Height, image.Width, image.Stride, 4, radius);
        }
    }

    /// <summary>Scales the colourfulness of every pixel around its luminance; 1 leaves the image unchanged.</summary>
    public static void Saturate(BgraImage image, double factor)
    {
        byte[] pixels = image.Pixels;
        for (int offset = 0; offset < pixels.Length; offset += 4)
        {
            double blue = pixels[offset];
            double green = pixels[offset + 1];
            double red = pixels[offset + 2];
            double luminance = 0.2126 * red + 0.7152 * green + 0.0722 * blue;
            pixels[offset] = ToByte(luminance + (blue - luminance) * factor);
            pixels[offset + 1] = ToByte(luminance + (green - luminance) * factor);
            pixels[offset + 2] = ToByte(luminance + (red - luminance) * factor);
        }
    }

    /// <summary>Returns the average colour of <paramref name="region"/> (clipped to the image), or null when it is empty.</summary>
    public static Color? GetAverageColor(BgraImage image, PixelRect region)
    {
        region = region.Intersect(new PixelRect(0, 0, image.Width, image.Height));
        if (region.IsEmpty)
        {
            return null;
        }

        long blue = 0;
        long green = 0;
        long red = 0;
        for (int y = region.Y; y < region.Bottom; y++)
        {
            int offset = y * image.Stride + region.X * 4;
            for (int x = 0; x < region.Width; x++, offset += 4)
            {
                blue += image.Pixels[offset];
                green += image.Pixels[offset + 1];
                red += image.Pixels[offset + 2];
            }
        }

        long count = (long)region.Width * region.Height;
        return Color.FromRgb((byte)(red / count), (byte)(green / count), (byte)(blue / count));
    }

    /// <summary>
    /// Box blurs <paramref name="lineCount"/> lines of <paramref name="lineLength"/> pixels with a sliding window.
    /// The steps let the same code walk rows (pixel step 4) or columns (pixel step = stride).
    /// </summary>
    private static void BlurLines(byte[] source, byte[] target, int lineLength, int lineCount, int pixelStep, int lineStep, int radius)
    {
        int window = 2 * radius + 1;
        int half = window / 2;
        for (int line = 0; line < lineCount; line++)
        {
            int lineStart = line * lineStep;
            int blue = 0;
            int green = 0;
            int red = 0;
            for (int index = -radius; index <= radius; index++)
            {
                int offset = lineStart + Math.Clamp(index, 0, lineLength - 1) * pixelStep;
                blue += source[offset];
                green += source[offset + 1];
                red += source[offset + 2];
            }

            for (int index = 0; index < lineLength; index++)
            {
                int offset = lineStart + index * pixelStep;
                target[offset] = (byte)((blue + half) / window);
                target[offset + 1] = (byte)((green + half) / window);
                target[offset + 2] = (byte)((red + half) / window);
                target[offset + 3] = 255;

                int added = lineStart + Math.Min(index + radius + 1, lineLength - 1) * pixelStep;
                int removed = lineStart + Math.Max(index - radius, 0) * pixelStep;
                blue += source[added] - source[removed];
                green += source[added + 1] - source[removed + 1];
                red += source[added + 2] - source[removed + 2];
            }
        }
    }

    private static byte ToByte(double value) => (byte)Math.Clamp(Math.Round(value), 0, 255);
}
