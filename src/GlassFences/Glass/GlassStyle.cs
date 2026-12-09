using GlassFences.Models;

namespace GlassFences.Glass;

/// <summary>The user's choices for the glass of every fence.</summary>
/// <param name="Appearance">Light or dark glass, or the Windows theme.</param>
/// <param name="Tint">Stored tint (see <see cref="GlassTint"/>), or null for the neutral tint.</param>
/// <param name="Opacity">Opacity of the tint, or null for the default of the theme.</param>
internal sealed record GlassStyle(AppearanceMode Appearance, string? Tint, double? Opacity)
{
    /// <summary>Neutral glass following the Windows theme.</summary>
    public static GlassStyle Default { get; } = new(AppearanceMode.System, null, null);

    /// <summary>Reads the style from the persisted settings.</summary>
    public static GlassStyle FromSettings(AppSettings settings) => new(settings.Appearance, settings.GlassTint, settings.GlassOpacity);
}
