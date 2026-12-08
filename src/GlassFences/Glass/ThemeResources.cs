using System.Windows;
using System.Windows.Media;

namespace GlassFences.Glass;

/// <summary>
/// Application-wide brushes ("Theme.*") used by menus, tooltips and dialogs, which are not drawn over a fence and
/// therefore follow the Windows theme rather than the wallpaper.
/// </summary>
internal static class ThemeResources
{
    private const string CurrentThemeKey = "Theme.Current";

    /// <summary>
    /// Returns the theme last applied to <paramref name="resources"/> (the user's light or dark choice included),
    /// or the Windows theme before the first call to <see cref="Apply"/>.
    /// </summary>
    public static GlassTheme GetCurrent(ResourceDictionary resources) => resources[CurrentThemeKey] as GlassTheme ?? ThemeService.Read();

    /// <summary>Writes the brushes of <paramref name="theme"/> into <paramref name="resources"/>.</summary>
    public static void Apply(ResourceDictionary resources, GlassTheme theme)
    {
        // Windows created later (dialogs) read it to match their title bar and backdrop.
        resources[CurrentThemeKey] = theme;
        if (theme.IsHighContrast)
        {
            ApplyHighContrast(resources);
            return;
        }

        bool isLight = theme.IsLight;
        byte surfaceAlpha = theme.IsTransparencyEnabled ? (byte)0xF2 : (byte)0xFF;
        Color foreground = isLight ? GlassPalette.DarkText : GlassPalette.LightText;
        Color ink = isLight ? Colors.Black : Colors.White;

        Set(resources, "Theme.WindowBrush", isLight ? Color.FromRgb(0xF3, 0xF3, 0xF3) : Color.FromRgb(0x20, 0x20, 0x20));
        Set(resources, "Theme.SurfaceBrush", isLight ? Color.FromArgb(surfaceAlpha, 0xF9, 0xF9, 0xFB) : Color.FromArgb(surfaceAlpha, 0x2A, 0x2A, 0x2E));
        Set(resources, "Theme.ForegroundBrush", foreground);
        Set(resources, "Theme.SecondaryForegroundBrush", WithAlpha(foreground, isLight ? 0xA6 : 0xB3));
        Set(resources, "Theme.BorderBrush", WithAlpha(ink, isLight ? 0x1F : 0x33));
        Set(resources, "Theme.HighlightBrush", WithAlpha(ink, isLight ? 0x12 : 0x1F));
        Set(resources, "Theme.SeparatorBrush", WithAlpha(ink, isLight ? 0x1A : 0x26));
        Set(resources, "Theme.ControlBrush", isLight ? Color.FromArgb(0xB3, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF));
        Set(resources, "Theme.ControlHoverBrush", isLight ? Color.FromArgb(0xE6, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF));
        Set(resources, "Theme.ControlBorderBrush", WithAlpha(ink, isLight ? 0x29 : 0x33));
        Set(resources, "Theme.AccentBrush", theme.AccentColor);
        Set(resources, "Theme.AccentForegroundBrush", GlassPalette.PickTextColor(theme.AccentColor));
        Set(resources, "Theme.ErrorBrush", isLight ? Color.FromRgb(0xC4, 0x2B, 0x1C) : Color.FromRgb(0xFF, 0x99, 0xA4));
        Set(resources, "Theme.SwitchTrackBrush", isLight ? Color.FromRgb(0xE3, 0xE3, 0xE8) : Color.FromRgb(0x48, 0x48, 0x4E));
        Set(resources, "Theme.SegmentSelectedBrush", isLight ? Colors.White : Color.FromRgb(0x63, 0x63, 0x69));

        // Fallback for glass styles (scroll bars) used outside a fence, which defines its own value.
        Set(resources, "Glass.ForegroundBrush", foreground);
    }

    private static void ApplyHighContrast(ResourceDictionary resources)
    {
        Set(resources, "Theme.WindowBrush", SystemColors.WindowColor);
        Set(resources, "Theme.SurfaceBrush", SystemColors.MenuColor);
        Set(resources, "Theme.ForegroundBrush", SystemColors.WindowTextColor);
        Set(resources, "Theme.SecondaryForegroundBrush", SystemColors.WindowTextColor);
        Set(resources, "Theme.BorderBrush", SystemColors.WindowTextColor);
        Set(resources, "Theme.HighlightBrush", SystemColors.HighlightColor);
        Set(resources, "Theme.SeparatorBrush", SystemColors.WindowTextColor);
        Set(resources, "Theme.ControlBrush", SystemColors.WindowColor);
        Set(resources, "Theme.ControlHoverBrush", SystemColors.WindowColor);
        Set(resources, "Theme.ControlBorderBrush", SystemColors.WindowTextColor);
        Set(resources, "Theme.AccentBrush", SystemColors.HighlightColor);
        Set(resources, "Theme.AccentForegroundBrush", SystemColors.HighlightTextColor);
        Set(resources, "Theme.ErrorBrush", SystemColors.WindowTextColor);
        Set(resources, "Theme.SwitchTrackBrush", SystemColors.GrayTextColor);
        Set(resources, "Theme.SegmentSelectedBrush", SystemColors.WindowColor);
        Set(resources, "Glass.ForegroundBrush", SystemColors.WindowTextColor);
    }

    private static void Set(ResourceDictionary resources, string key, Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        resources[key] = brush;
    }

    private static Color WithAlpha(Color color, int alpha) => Color.FromArgb((byte)alpha, color.R, color.G, color.B);
}
