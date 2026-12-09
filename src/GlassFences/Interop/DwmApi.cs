using System.Runtime.InteropServices;

namespace GlassFences.Interop;

/// <summary>Desktop Window Manager functions used for the Windows 11 backdrop of dialogs.</summary>
internal static class DwmApi
{
    public const int DwmwaUseImmersiveDarkMode = 20;
    public const int DwmwaWindowCornerPreference = 33;
    public const int DwmwaSystemBackdropType = 38;

    public const int DwmwcpRound = 2;
    public const int DwmsbtTransientWindow = 3;

    [DllImport("dwmapi.dll")]
    public static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int valueSize);

    [DllImport("dwmapi.dll")]
    public static extern int DwmExtendFrameIntoClientArea(nint hwnd, ref DwmMargins margins);
}

[StructLayout(LayoutKind.Sequential)]
internal struct DwmMargins
{
    public int Left;
    public int Right;
    public int Top;
    public int Bottom;
}
