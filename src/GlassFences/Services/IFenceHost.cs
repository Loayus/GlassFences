using GlassFences.Models;

namespace GlassFences.Services;

/// <summary>Services and fence-level actions a fence window delegates to its owner.</summary>
internal interface IFenceHost
{
    /// <summary>Shared Explorer context menu.</summary>
    ShellContextMenu ShellMenu { get; }

    /// <summary>Returns what the fence <paramref name="fenceId"/> needs to snap during a move or a resize.</summary>
    SnapContext GetSnapContext(Guid fenceId, double dpiScale);

    /// <summary>Called when the user finished moving or resizing a fence.</summary>
    void CommitBounds(Guid fenceId, PixelRect bounds);
}
