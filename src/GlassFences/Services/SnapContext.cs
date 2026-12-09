using GlassFences.Models;

namespace GlassFences.Services;

/// <summary>Everything a fence needs to snap while it is moved or resized, in physical pixels.</summary>
/// <param name="IsEnabled">False when magnetism is turned off in the settings.</param>
/// <param name="Others">Glass bounds of the other visible fences.</param>
/// <param name="WorkAreas">Work area of every monitor.</param>
/// <param name="Options">Snap distances, already converted to physical pixels.</param>
internal sealed record SnapContext(bool IsEnabled, IReadOnlyList<PixelRect> Others, IReadOnlyList<PixelRect> WorkAreas, SnapOptions Options);
