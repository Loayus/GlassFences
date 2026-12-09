namespace GlassFences.ViewModels;

/// <summary>Group of settings changed in the settings window, so that only the matching part is applied again.</summary>
internal enum SettingsArea
{
    /// <summary>Launch at Windows startup.</summary>
    Startup,

    /// <summary>"Nouvelle fence" entry of the desktop right-click menu.</summary>
    DesktopMenu,

    /// <summary>Double-click on the desktop to hide everything.</summary>
    DoubleClickHide,

    /// <summary>Magnetism and grid; read on each move, nothing to apply.</summary>
    Snapping,

    /// <summary>Theme, tint and opacity of the glass.</summary>
    Glass,

    /// <summary>Size of the icons in the fences.</summary>
    IconSize,

    /// <summary>Folder of the new fences; read on each creation, nothing to apply.</summary>
    Folders,
}
