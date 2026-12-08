namespace GlassFences.Models;

/// <summary>Global, user-editable application settings.</summary>
public sealed class AppSettings
{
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
}
