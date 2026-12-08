using System.Runtime.InteropServices;

namespace GlassFences.Interop;

/// <summary>P/Invoke declarations for gdi32.dll.</summary>
internal static class Gdi32
{
    public const uint DibRgbColors = 0;

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool DeleteObject(nint handle);

    [DllImport("gdi32.dll")]
    public static extern int GetObject(nint handle, int size, out NativeBitmap bitmap);

    [DllImport("gdi32.dll")]
    public static extern nint CreateCompatibleDC(nint hdc);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool DeleteDC(nint hdc);

    [DllImport("gdi32.dll")]
    public static extern int GetDIBits(nint hdc, nint bitmap, uint startScan, uint scanLines, [Out] byte[] bits,
        ref BitmapInfoHeader info, uint usage);
}

/// <summary>Win32 BITMAP.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeBitmap
{
    public int Type;
    public int Width;
    public int Height;
    public int WidthBytes;
    public ushort Planes;
    public ushort BitsPixel;
    public nint Bits;
}

/// <summary>Win32 BITMAPINFOHEADER followed by room for the (unused) color table.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct BitmapInfoHeader
{
    public int Size;
    public int Width;
    public int Height;
    public ushort Planes;
    public ushort BitCount;
    public uint Compression;
    public uint SizeImage;
    public int XPelsPerMeter;
    public int YPelsPerMeter;
    public uint ClrUsed;
    public uint ClrImportant;

    // GetDIBits may write up to three color masks after the header.
    public uint Mask0;
    public uint Mask1;
    public uint Mask2;
}
