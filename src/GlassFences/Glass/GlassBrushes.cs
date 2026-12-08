using System.Windows;
using System.Windows.Media;

namespace GlassFences.Glass;

/// <summary>
/// Turns computed glass colours into the "Glass.*" brushes that a fence template uses, so that fences and the
/// preview of the settings window are drawn the same way.
/// </summary>
internal static class GlassBrushes
{
    /// <summary>Writes the brushes of a glass surface into <paramref name="resources"/>.</summary>
    /// <param name="resources">Resources of the element that hosts the glass template.</param>
    /// <param name="colors">Colours computed for the surface.</param>
    /// <param name="backdrop">
    /// Brush showing the frosted wallpaper behind the surface, or null when it is not shown (opaque surface).
    /// </param>
    public static void Apply(ResourceDictionary resources, GlassColors colors, Brush? backdrop)
    {
        if (backdrop is not null)
        {
            resources["Glass.BaseBrush"] = backdrop;
            resources["Glass.FillBrush"] = CreateSolid(colors.Fill);
        }
        else
        {
            resources["Glass.BaseBrush"] = CreateSolid(colors.Fill);
            resources["Glass.FillBrush"] = Brushes.Transparent;
        }

        resources["Glass.ForegroundBrush"] = CreateSolid(colors.Foreground);
        resources["Glass.SecondaryForegroundBrush"] = CreateSolid(colors.SecondaryForeground);
        resources["Glass.HoverBrush"] = CreateSolid(colors.Hover);
        resources["Glass.SelectionBrush"] = CreateSolid(colors.Selection);
        resources["Glass.SelectionBorderBrush"] = CreateSolid(Color.FromArgb(0x59, colors.Foreground.R, colors.Foreground.G, colors.Foreground.B));
        resources["Glass.RimBrush"] = CreateRim(colors);
        resources["Glass.SpecularBrush"] = CreateSpecular(colors.Specular);
    }

    private static Brush CreateRim(GlassColors colors)
    {
        var middle = Color.FromArgb(
            (byte)((colors.RimHighlight.A + colors.RimShade.A) / 2), colors.RimHighlight.R, colors.RimHighlight.G, colors.RimHighlight.B);
        var brush = new LinearGradientBrush(
            new GradientStopCollection
            {
                new(colors.RimHighlight, 0),
                new(middle, 0.35),
                new(colors.RimShade, 1),
            },
            new Point(0, 0),
            new Point(1, 1));
        brush.Freeze();
        return brush;
    }

    private static Brush CreateSpecular(Color specular)
    {
        var brush = new LinearGradientBrush(
            new GradientStopCollection
            {
                new(specular, 0),
                new(Color.FromArgb((byte)(specular.A / 4), specular.R, specular.G, specular.B), 0.18),
                new(Color.FromArgb(0, specular.R, specular.G, specular.B), 0.5),
            },
            new Point(0, 0),
            new Point(0, 1));
        brush.Freeze();
        return brush;
    }

    private static Brush CreateSolid(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
