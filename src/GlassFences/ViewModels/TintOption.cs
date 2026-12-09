using System.Windows.Media;
using GlassFences.Glass;

namespace GlassFences.ViewModels;

/// <summary>A tint offered in the settings window.</summary>
/// <param name="Name">Name shown as a tooltip.</param>
/// <param name="Value">Value stored in the configuration (see <see cref="GlassTint"/>); null for the neutral tint.</param>
/// <param name="SwatchColor">Colour of the swatch.</param>
internal sealed record TintOption(string Name, string? Value, Color SwatchColor)
{
    /// <summary>True for the neutral tint, drawn as a light and dark swatch.</summary>
    public bool IsNeutral => Value is null;

    /// <summary>Returns the offered tints; a stored colour that is not one of them is added as a custom tint.</summary>
    /// <param name="accentColor">Current Windows accent colour, shown on the accent swatch.</param>
    /// <param name="storedValue">Tint currently stored in the configuration.</param>
    public static IReadOnlyList<TintOption> CreateOptions(Color accentColor, string? storedValue)
    {
        var options = new List<TintOption>
        {
            new("Neutre", null, Colors.Gray),
            new("Couleur d'accentuation de Windows", GlassTint.AccentValue, accentColor),
            CreatePreset("Bleu", 0x0A, 0x84, 0xFF),
            CreatePreset("Indigo", 0x5E, 0x5C, 0xE6),
            CreatePreset("Violet", 0xBF, 0x5A, 0xF2),
            CreatePreset("Rose", 0xFF, 0x37, 0x5F),
            CreatePreset("Orange", 0xFF, 0x9F, 0x0A),
            CreatePreset("Vert", 0x30, 0xD1, 0x58),
            CreatePreset("Graphite", 0x8E, 0x8E, 0x93),
        };

        if (storedValue is not null && FindMatch(options, storedValue) is null && GlassTint.TryParse(storedValue, out var custom))
        {
            options.Add(new TintOption("Personnalisée", GlassTint.Format(custom), custom));
        }

        return options;
    }

    /// <summary>Returns the option matching a stored value, ignoring case and spaces; null when none matches.</summary>
    public static TintOption? FindMatch(IEnumerable<TintOption> options, string? storedValue)
    {
        string? normalized = string.IsNullOrWhiteSpace(storedValue) ? null : storedValue.Trim();
        return options.FirstOrDefault(option => string.Equals(option.Value, normalized, StringComparison.OrdinalIgnoreCase));
    }

    private static TintOption CreatePreset(string name, byte red, byte green, byte blue)
    {
        var color = Color.FromRgb(red, green, blue);
        return new TintOption(name, GlassTint.Format(color), color);
    }
}
