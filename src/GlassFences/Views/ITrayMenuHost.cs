using GlassFences.Models;

namespace GlassFences.Views;

/// <summary>State and actions offered by the notification area menu.</summary>
internal interface ITrayMenuHost
{
    /// <summary>Configured fences, listed in the menu.</summary>
    IReadOnlyList<FenceConfig> Fences { get; }

    /// <summary>True while the icons and fences are hidden.</summary>
    bool IsDesktopHidden { get; }

    /// <summary>Creates a fence with its own new folder.</summary>
    void CreateFence();

    /// <summary>Creates a fence showing an existing folder chosen by the user.</summary>
    void CreateFenceFromFolder();

    /// <summary>Asks for a new name for the fence.</summary>
    void RenameFence(Guid fenceId);

    /// <summary>Opens the folder of the fence in Explorer.</summary>
    void OpenFenceFolder(Guid fenceId);

    /// <summary>Removes the fence after confirmation; its folder is kept.</summary>
    void DeleteFence(Guid fenceId);

    /// <summary>Hides or shows the icons and the fences.</summary>
    void ToggleDesktopHidden();

    /// <summary>Opens the settings window.</summary>
    void ShowSettings();

    /// <summary>Quits the application; the fences disappear until the next start.</summary>
    void Exit();
}
