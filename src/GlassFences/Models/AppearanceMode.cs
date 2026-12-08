namespace GlassFences.Models;

/// <summary>Whether the glass is light or dark.</summary>
public enum AppearanceMode
{
    /// <summary>Follows the light or dark theme of Windows apps.</summary>
    System,

    /// <summary>Always light glass.</summary>
    Light,

    /// <summary>Always dark glass.</summary>
    Dark,
}
