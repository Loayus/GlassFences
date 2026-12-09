namespace GlassFences.Models;

/// <summary>Global, user-editable application settings.</summary>
public sealed class AppSettings
{
    /// <summary>Smallest icon size offered, in device independent pixels.</summary>
    public const int MinimumIconSize = 24;

    /// <summary>Largest icon size offered, in device independent pixels.</summary>
    public const int MaximumIconSize = 96;

    /// <summary>Folder in which new fences create their own folder. Null means the default location.</summary>
    public string? FencesRootFolder { get; set; }

    /// <summary>Whether the application is launched when the user logs on to Windows.</summary>
    public bool IsStartWithWindowsEnabled { get; set; } = true;

    /// <summary>Whether "Nouvelle fence" is added to the right-click menu of the desktop.</summary>
    public bool IsDesktopMenuEnabled { get; set; } = true;

    /// <summary>Whether double-clicking an empty area of the desktop hides (or shows) the icons and the fences.</summary>
    public bool IsDoubleClickHideEnabled { get; set; } = true;

    /// <summary>Whether fences are attracted by the grid, the screen edges and the other fences.</summary>
    public bool IsSnappingEnabled { get; set; } = true;

    /// <summary>Grid step, in device independent pixels.</summary>
    public int GridSize { get; set; } = 10;

    /// <summary>Distance at which an edge is attracted, in device independent pixels.</summary>
    public int SnapDistance { get; set; } = 14;

    /// <summary>Light or dark glass; <see cref="AppearanceMode.System"/> follows the Windows theme.</summary>
    public AppearanceMode Appearance { get; set; } = AppearanceMode.System;

    /// <summary>
    /// Tint of the glass: <c>accent</c> for the Windows accent colour, a <c>#RRGGBB</c> colour, or null for the
    /// neutral tint of the theme.
    /// </summary>
    public string? GlassTint { get; set; }

    /// <summary>Opacity of the tint, from 0 to 1, or null for the default of the theme.</summary>
    public double? GlassOpacity { get; set; }

    /// <summary>Size of the icons in the fences, in device independent pixels.</summary>
    public int IconSize { get; set; } = 48;

    /// <summary>Keeps an icon size, possibly edited by hand in the configuration, within the supported range.</summary>
    public static int ClampIconSize(int size) => Math.Clamp(size, MinimumIconSize, MaximumIconSize);
}
