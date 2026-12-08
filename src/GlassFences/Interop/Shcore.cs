using System.Runtime.InteropServices;

namespace GlassFences.Interop;

/// <summary>P/Invoke declarations for shcore.dll (per-monitor DPI).</summary>
internal static class Shcore
{
    public const int MdtEffectiveDpi = 0;

    [DllImport("shcore.dll")]
    public static extern int GetDpiForMonitor(nint monitor, int dpiType, out uint dpiX, out uint dpiY);
}
