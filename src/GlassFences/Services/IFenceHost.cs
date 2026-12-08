using GlassFences.Glass;
using GlassFences.Interop;
using GlassFences.Models;

namespace GlassFences.Services;

/// <summary>Services and fence-level actions a fence window delegates to its owner.</summary>
internal interface IFenceHost
{
    /// <summary>Shared Explorer context menu.</summary>
    ShellContextMenu ShellMenu { get; }

    /// <summary>Wallpaper backdrop and appearance settings used to render the glass.</summary>
    GlassEnvironment Glass { get; }

    /// <summary>Returns what the fence <paramref name="fenceId"/> needs to snap during a move or a resize.</summary>
    SnapContext GetSnapContext(Guid fenceId, double dpiScale);

    /// <summary>Called when the user finished moving or resizing a fence.</summary>
    void CommitBounds(Guid fenceId, PixelRect bounds);

    /// <summary>Creates a fence with its own new folder, centered on <paramref name="location"/> when given.</summary>
    void CreateFence(NativePoint? location);

    /// <summary>Lets the user pick an existing folder and creates a fence showing it.</summary>
    void CreateFenceFromFolder(NativePoint? location);

    /// <summary>Renames a fence (and its folder when the folder was created by the application and still matches).</summary>
    void RenameFence(Guid fenceId, string title);

    /// <summary>Stores whether the fence is rolled up.</summary>
    void SetFenceRolledUp(Guid fenceId, bool isRolledUp);

    /// <summary>Stores whether the fence stays visible when the desktop is hidden, and applies it at once.</summary>
    void SetFenceAlwaysVisible(Guid fenceId, bool isAlwaysVisible);

    /// <summary>Lets the user pick another folder for the fence.</summary>
    void ChangeFenceFolder(Guid fenceId);

    /// <summary>Removes the fence after confirmation. Its folder and files are never deleted.</summary>
    void DeleteFence(Guid fenceId);

    /// <summary>Opens the settings window.</summary>
    void ShowSettings();
}
