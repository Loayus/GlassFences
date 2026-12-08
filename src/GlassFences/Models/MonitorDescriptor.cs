namespace GlassFences.Models;

/// <summary>Snapshot of one monitor: bounds and work area in physical pixels, and its DPI scale (1.0 = 96 DPI).</summary>
public sealed record MonitorDescriptor(PixelRect Bounds, PixelRect WorkArea, double DpiScale, bool IsPrimary);
