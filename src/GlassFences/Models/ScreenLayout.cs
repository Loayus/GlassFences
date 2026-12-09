namespace GlassFences.Models;

/// <summary>Fence positions for one given screen configuration (resolution, arrangement and DPI of each monitor).</summary>
public sealed class ScreenLayout
{
    /// <summary>Bounds of the glass surface of each fence, in physical screen pixels.</summary>
    public Dictionary<Guid, PixelRect> FenceBounds { get; set; } = new();
}
