using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using GlassFences.Interop;

namespace GlassFences.Glass;

/// <summary>
/// Gives ordinary windows (dialogs, settings) the Windows 11 acrylic backdrop. Unlike fences, these windows float
/// above applications, so a real backdrop blur by DWM is the right tool for them.
/// </summary>
internal static class WindowBackdrop
{
    /// <summary>First Windows 11 build (22H2) that supports DWMWA_SYSTEMBACKDROP_TYPE.</summary>
    private const int SystemBackdropMinimumBuild = 22621;

    /// <summary>
    /// Applies the dark or light title bar and, when supported, the acrylic backdrop. Call it once the window handle
    /// exists. Returns false when the backdrop is unavailable, in which case the window keeps its opaque background.
    /// </summary>
    public static bool TryApply(Window window, GlassTheme theme)
    {
        nint hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == 0)
        {
            return false;
        }

        int isDark = theme.IsLight ? 0 : 1;
        DwmApi.DwmSetWindowAttribute(hwnd, DwmApi.DwmwaUseImmersiveDarkMode, ref isDark, sizeof(int));
        int corner = DwmApi.DwmwcpRound;
        DwmApi.DwmSetWindowAttribute(hwnd, DwmApi.DwmwaWindowCornerPreference, ref corner, sizeof(int));

        if (Environment.OSVersion.Version.Build < SystemBackdropMinimumBuild
            || !theme.IsTransparencyEnabled
            || theme.IsHighContrast
            || HwndSource.FromHwnd(hwnd) is not { CompositionTarget: { } target })
        {
            return false;
        }

        int backdrop = DwmApi.DwmsbtTransientWindow;
        if (DwmApi.DwmSetWindowAttribute(hwnd, DwmApi.DwmwaSystemBackdropType, ref backdrop, sizeof(int)) != 0)
        {
            return false;
        }

        // WPF must clear to transparent and the frame must cover the client area for the backdrop to show through.
        target.BackgroundColor = Colors.Transparent;
        var margins = new DwmMargins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
        DwmApi.DwmExtendFrameIntoClientArea(hwnd, ref margins);
        window.Background = Brushes.Transparent;
        return true;
    }
}
