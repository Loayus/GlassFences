using System.Runtime.InteropServices;

namespace GlassFences.Interop;

/// <summary>Win32 POINT, in physical screen pixels.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativePoint
{
    public int X;
    public int Y;

    public NativePoint(int x, int y)
    {
        X = x;
        Y = y;
    }
}

/// <summary>Win32 RECT, in physical screen pixels.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeRect
{
    public int Left;
    public int Top;
    public int Right;
    public int Bottom;

    public readonly int Width => Right - Left;

    public readonly int Height => Bottom - Top;
}

/// <summary>Win32 WINDOWPOS, received with WM_WINDOWPOSCHANGING.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct WindowPos
{
    public nint Hwnd;
    public nint HwndInsertAfter;
    public int X;
    public int Y;
    public int Cx;
    public int Cy;
    public uint Flags;
}

/// <summary>Win32 MONITORINFO.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct MonitorInfo
{
    public int Size;
    public NativeRect Monitor;
    public NativeRect WorkArea;
    public uint Flags;
}

/// <summary>Win32 COPYDATASTRUCT, used to forward commands between instances.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct CopyDataStruct
{
    public nint Data;
    public int DataLength;
    public nint DataPointer;
}
