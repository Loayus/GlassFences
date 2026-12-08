using System.Windows.Media;

namespace GlassFences.Glass;

/// <summary>Colours of one glass surface, as computed by <see cref="GlassPalette"/>.</summary>
/// <param name="Fill">Tint painted over the blurred wallpaper; opaque when the backdrop is not visible.</param>
/// <param name="Foreground">Text and glyph colour, chosen for contrast against the tinted backdrop.</param>
/// <param name="SecondaryForeground">Colour of secondary text (placeholders, counters).</param>
/// <param name="RimHighlight">Colour of the 1 px rim at its brightest (top left).</param>
/// <param name="RimShade">Colour of the 1 px rim at its dimmest (bottom right).</param>
/// <param name="Specular">Colour at the top of the specular highlight, which fades out downwards.</param>
/// <param name="Hover">Background of a hovered item.</param>
/// <param name="Selection">Background of a selected item.</param>
/// <param name="IsBackdropVisible">Whether the blurred wallpaper is shown under the tint.</param>
internal sealed record GlassColors(
    Color Fill,
    Color Foreground,
    Color SecondaryForeground,
    Color RimHighlight,
    Color RimShade,
    Color Specular,
    Color Hover,
    Color Selection,
    bool IsBackdropVisible);
