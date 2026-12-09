using GlassFences.Interop;
using GlassFences.Models;

namespace GlassFences.Services;

/// <summary>Enumerates monitors and resolves per-monitor DPI.</summary>
internal static class MonitorService
{
    /// <summary>Returns every active monitor, primary first.</summary>
    public static IReadOnlyList<MonitorDescriptor> GetMonitors()
    {
        var monitors = new List<MonitorDescriptor>();
        User32.EnumDisplayMonitors(0, 0, (nint monitor, nint _, ref NativeRect _, nint _) =>
        {
            var descriptor = Describe(monitor);
            if (descriptor is not null)
            {
                monitors.Add(descriptor);
            }

            return true;
        }, 0);

        return monitors
            .OrderByDescending(monitor => monitor.IsPrimary)
            .ThenBy(monitor => monitor.Bounds.X)
            .ThenBy(monitor => monitor.Bounds.Y)
            .ToList();
    }

    /// <summary>Returns the monitor that contains the largest part of <paramref name="rect"/>.</summary>
    public static MonitorDescriptor GetMonitorForRect(PixelRect rect)
    {
        var nativeRect = new NativeRect { Left = rect.X, Top = rect.Y, Right = rect.Right, Bottom = rect.Bottom };
        nint handle = User32.MonitorFromRect(ref nativeRect, User32.MonitorDefaultToNearest);
        return Describe(handle) ?? GetMonitors()[0];
    }

    /// <summary>Returns the monitor under the given screen point.</summary>
    public static MonitorDescriptor GetMonitorForPoint(int x, int y)
    {
        nint handle = User32.MonitorFromPoint(new NativePoint(x, y), User32.MonitorDefaultToNearest);
        return Describe(handle) ?? GetMonitors()[0];
    }

    /// <summary>Returns the DPI scale (1.0 = 96 DPI) of the monitor that contains <paramref name="rect"/>.</summary>
    public static double GetDpiScaleForRect(PixelRect rect) => GetMonitorForRect(rect).DpiScale;

    private static MonitorDescriptor? Describe(nint handle)
    {
        var info = new MonitorInfo { Size = System.Runtime.InteropServices.Marshal.SizeOf<MonitorInfo>() };
        if (handle == 0 || !User32.GetMonitorInfo(handle, ref info))
        {
            return null;
        }

        double dpiScale = 1.0;
        if (Shcore.GetDpiForMonitor(handle, Shcore.MdtEffectiveDpi, out uint dpiX, out _) == 0 && dpiX > 0)
        {
            dpiScale = dpiX / 96.0;
        }

        return new MonitorDescriptor(
            ToPixelRect(info.Monitor),
            ToPixelRect(info.WorkArea),
            dpiScale,
            (info.Flags & User32.MonitorInfoPrimary) != 0);
    }

    private static PixelRect ToPixelRect(NativeRect rect) => PixelRect.FromEdges(rect.Left, rect.Top, rect.Right, rect.Bottom);
}
