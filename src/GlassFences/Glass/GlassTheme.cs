using System.Windows.Media;

namespace GlassFences.Glass;

/// <summary>Windows appearance settings that drive the glass rendering.</summary>
/// <param name="IsLight">True when Windows apps use the light theme.</param>
/// <param name="IsTransparencyEnabled">The Windows "Transparency effects" setting; when off, surfaces are opaque.</param>
/// <param name="IsHighContrast">True when a high contrast theme is active; the system colours are then used as is.</param>
/// <param name="SystemWindowColor">Window background colour of the active (high contrast) theme.</param>
/// <param name="SystemTextColor">Window text colour of the active (high contrast) theme.</param>
internal sealed record GlassTheme(
    bool IsLight,
    bool IsTransparencyEnabled,
    bool IsHighContrast,
    Color SystemWindowColor,
    Color SystemTextColor)
{
    /// <summary>Accent colour used when Windows does not provide one.</summary>
    public static readonly Color DefaultAccentColor = Color.FromRgb(0x00, 0x67, 0xC0);

    /// <summary>The Windows accent colour, used for primary buttons and toggles.</summary>
    public Color AccentColor { get; init; } = DefaultAccentColor;

    /// <summary>Theme used before the real settings are known: dark, translucent.</summary>
    public static GlassTheme Default { get; } = new(false, true, false, Colors.White, Colors.Black);
}
