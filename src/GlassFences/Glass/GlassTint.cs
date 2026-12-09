using System.Globalization;
using System.Windows.Media;

namespace GlassFences.Glass;

/// <summary>Reads and writes the tint stored in the configuration (<c>accent</c>, <c>#RRGGBB</c> or nothing).</summary>
internal static class GlassTint
{
    /// <summary>Stored value meaning "the Windows accent colour", which then follows the system setting.</summary>
    public const string AccentValue = "accent";

    /// <summary>Returns the colour of a stored tint, or null for the neutral tint (missing or unreadable value).</summary>
    public static Color? Resolve(string? value, Color accentColor)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (string.Equals(value.Trim(), AccentValue, StringComparison.OrdinalIgnoreCase))
        {
            return accentColor;
        }

        return TryParse(value, out var color) ? color : null;
    }

    /// <summary>Formats a colour as stored in the configuration.</summary>
    public static string Format(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    /// <summary>Parses a <c>#RRGGBB</c> colour.</summary>
    public static bool TryParse(string value, out Color color)
    {
        color = default;
        string trimmed = value.Trim();
        if (trimmed.Length != 7 || trimmed[0] != '#'
            || !int.TryParse(trimmed.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int rgb))
        {
            return false;
        }

        color = Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        return true;
    }
}
