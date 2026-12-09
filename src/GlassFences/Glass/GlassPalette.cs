using System.Windows.Media;

namespace GlassFences.Glass;

/// <summary>
/// Computes the colours of a glass surface from the Windows theme and the average colour of the wallpaper behind it.
/// The text colour is the one with the best contrast; when even that one is below the WCAG AA ratio, the tint is
/// made more opaque until the text is readable.
/// </summary>
internal static class GlassPalette
{
    /// <summary>Default tint opacity in the light theme.</summary>
    public const double DefaultLightOpacity = 0.22;

    /// <summary>Default tint opacity in the dark theme.</summary>
    public const double DefaultDarkOpacity = 0.34;

    /// <summary>Highest opacity the automatic contrast correction may reach.</summary>
    public const double MaximumAutomaticOpacity = 0.85;

    /// <summary>
    /// Share of a custom tint in the glass colour; the rest is the light or dark glass of the theme, so that a
    /// tinted glass still looks light in the light theme and dark in the dark theme.
    /// </summary>
    public const double CustomTintStrength = 0.6;

    private const double OpacityStep = 0.03;

    /// <summary>Text colour used on dark surfaces.</summary>
    public static readonly Color LightText = Colors.White;

    /// <summary>Text colour used on light surfaces.</summary>
    public static readonly Color DarkText = Color.FromRgb(0x1B, 0x1B, 0x1F);

    private static readonly Color LightTint = Colors.White;
    private static readonly Color DarkTint = Color.FromRgb(0x1C, 0x1C, 0x22);
    private static readonly Color OpaqueLightSurface = Color.FromRgb(0xF3, 0xF3, 0xF5);
    private static readonly Color OpaqueDarkSurface = Color.FromRgb(0x2B, 0x2B, 0x30);

    /// <summary>Computes the colours of a surface.</summary>
    /// <param name="theme">Current Windows appearance settings.</param>
    /// <param name="averageBackdrop">Average colour of the blurred wallpaper under the surface; null when unknown.</param>
    /// <param name="customTint">Tint chosen by the user, or null for the theme tint.</param>
    /// <param name="customOpacity">Tint opacity chosen by the user, or null for the theme default.</param>
    public static GlassColors Compute(GlassTheme theme, Color? averageBackdrop, Color? customTint = null, double? customOpacity = null)
    {
        if (theme.IsHighContrast)
        {
            return ComputeHighContrast(theme);
        }

        bool isBackdropVisible = theme.IsTransparencyEnabled && averageBackdrop is not null;
        Color themeTint = theme.IsLight ? LightTint : DarkTint;
        Color tint = customTint is { } custom ? ContrastHelper.Blend(custom, CustomTintStrength, themeTint) : themeTint;
        Color surface;
        Color fill;

        if (isBackdropVisible)
        {
            double opacity = Math.Clamp(customOpacity ?? (theme.IsLight ? DefaultLightOpacity : DefaultDarkOpacity), 0, 1);
            double maximumOpacity = Math.Max(opacity, MaximumAutomaticOpacity);
            surface = ContrastHelper.Blend(tint, opacity, averageBackdrop!.Value);
            while (GetBestTextContrast(surface) < ContrastHelper.MinimumTextContrast && opacity < maximumOpacity)
            {
                opacity = Math.Min(maximumOpacity, opacity + OpacityStep);
                surface = ContrastHelper.Blend(tint, opacity, averageBackdrop.Value);
            }

            fill = WithOpacity(tint, opacity);
        }
        else
        {
            // Mix a custom tint into the theme surface so that the user's colour stays recognisable while opaque.
            Color baseSurface = theme.IsLight ? OpaqueLightSurface : OpaqueDarkSurface;
            surface = customTint is null ? baseSurface : ContrastHelper.Blend(customTint.Value, 0.35, baseSurface);
            fill = surface;
        }

        Color foreground = PickTextColor(surface);
        bool hasLightText = foreground == LightText;
        Color accent = hasLightText ? Colors.White : Colors.Black;

        return new GlassColors(
            Fill: fill,
            Foreground: foreground,
            SecondaryForeground: WithOpacity(foreground, hasLightText ? 0.8 : 0.72),
            RimHighlight: isBackdropVisible ? WithOpacity(Colors.White, theme.IsLight ? 0.65 : 0.5) : WithOpacity(accent, 0.16),
            RimShade: isBackdropVisible ? WithOpacity(Colors.White, theme.IsLight ? 0.2 : 0.14) : WithOpacity(accent, 0.08),
            Specular: WithOpacity(Colors.White, isBackdropVisible ? (theme.IsLight ? 0.35 : 0.18) : (theme.IsLight ? 0.5 : 0.05)),
            Hover: WithOpacity(accent, hasLightText ? 0.12 : 0.06),
            Selection: WithOpacity(accent, hasLightText ? 0.24 : 0.12),
            IsBackdropVisible: isBackdropVisible);
    }

    /// <summary>Returns the text colour (light or dark) with the best contrast against <paramref name="surface"/>.</summary>
    public static Color PickTextColor(Color surface) =>
        ContrastHelper.GetContrastRatio(LightText, surface) >= ContrastHelper.GetContrastRatio(DarkText, surface)
            ? LightText
            : DarkText;

    private static double GetBestTextContrast(Color surface) =>
        Math.Max(ContrastHelper.GetContrastRatio(LightText, surface), ContrastHelper.GetContrastRatio(DarkText, surface));

    private static GlassColors ComputeHighContrast(GlassTheme theme)
    {
        Color window = WithOpacity(theme.SystemWindowColor, 1);
        Color text = WithOpacity(theme.SystemTextColor, 1);
        return new GlassColors(window, text, text, text, text, Colors.Transparent,
            WithOpacity(text, 0.15), WithOpacity(text, 0.3), IsBackdropVisible: false);
    }

    private static Color WithOpacity(Color color, double opacity) =>
        Color.FromArgb((byte)Math.Round(Math.Clamp(opacity, 0, 1) * 255), color.R, color.G, color.B);
}
