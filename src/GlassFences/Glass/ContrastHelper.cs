using System.Windows.Media;

namespace GlassFences.Glass;

/// <summary>Colour maths from the WCAG 2.x definitions of relative luminance and contrast ratio.</summary>
internal static class ContrastHelper
{
    /// <summary>Minimum contrast ratio for normal size text (WCAG level AA).</summary>
    public const double MinimumTextContrast = 4.5;

    /// <summary>Returns the relative luminance of an opaque colour, from 0 (black) to 1 (white).</summary>
    public static double GetRelativeLuminance(Color color) =>
        0.2126 * ToLinear(color.R) + 0.7152 * ToLinear(color.G) + 0.0722 * ToLinear(color.B);

    /// <summary>Returns the contrast ratio between two opaque colours, from 1 (identical) to 21 (black on white).</summary>
    public static double GetContrastRatio(Color first, Color second)
    {
        double firstLuminance = GetRelativeLuminance(first);
        double secondLuminance = GetRelativeLuminance(second);
        double lighter = Math.Max(firstLuminance, secondLuminance);
        double darker = Math.Min(firstLuminance, secondLuminance);
        return (lighter + 0.05) / (darker + 0.05);
    }

    /// <summary>Returns the opaque colour seen when <paramref name="overlay"/> is painted with <paramref name="opacity"/> over <paramref name="background"/>.</summary>
    public static Color Blend(Color overlay, double opacity, Color background)
    {
        opacity = Math.Clamp(opacity, 0, 1);
        return Color.FromRgb(
            BlendChannel(overlay.R, background.R, opacity),
            BlendChannel(overlay.G, background.G, opacity),
            BlendChannel(overlay.B, background.B, opacity));
    }

    private static byte BlendChannel(byte overlay, byte background, double opacity) =>
        (byte)Math.Round(overlay * opacity + background * (1 - opacity));

    private static double ToLinear(byte channel)
    {
        double value = channel / 255.0;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
