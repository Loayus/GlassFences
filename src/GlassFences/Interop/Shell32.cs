using System.Runtime.InteropServices;
using IComDataObject = System.Runtime.InteropServices.ComTypes.IDataObject;

namespace GlassFences.Interop;

/// <summary>P/Invoke declarations for shell32.dll.</summary>
internal static class Shell32
{
    public const uint FoMove = 0x0001;
    public const uint FoCopy = 0x0002;

    public const ushort FofAllowUndo = 0x0040;
    public const ushort FofNoConfirmMkDir = 0x0200;

    public const uint DropEffectNone = 0;
    public const uint DropEffectCopy = 1;
    public const uint DropEffectMove = 2;
    public const uint DropEffectLink = 4;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    public static extern int SHParseDisplayName(string name, nint bindContext, out nint pidl, uint attributesIn, out uint attributesOut);

    [DllImport("shell32.dll")]
    public static extern int SHBindToParent(nint pidl, [MarshalAs(UnmanagedType.LPStruct)] Guid riid,
        [MarshalAs(UnmanagedType.Interface)] out object parent, out nint childPidl);

    [DllImport("shell32.dll")]
    public static extern int SHBindToObject(nint parentFolder, nint pidl, nint bindContext,
        [MarshalAs(UnmanagedType.LPStruct)] Guid riid, [MarshalAs(UnmanagedType.Interface)] out object result);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    public static extern int SHCreateItemFromParsingName(string path, nint bindContext,
        [MarshalAs(UnmanagedType.LPStruct)] Guid riid, [MarshalAs(UnmanagedType.Interface)] out object item);

    [DllImport("shell32.dll")]
    public static extern void ILFree(nint pidl);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    public static extern int SHFileOperation(ref ShFileOpStruct operation);

    [DllImport("shell32.dll")]
    public static extern int SHDoDragDrop(nint hwnd, IComDataObject dataObject, nint dropSource, uint allowedEffects, out uint effect);
}

/// <summary>Win32 SHFILEOPSTRUCTW (64-bit layout).</summary>
[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct ShFileOpStruct
{
    public nint Hwnd;
    public uint Function;

    /// <summary>Double null-terminated list of source paths.</summary>
    public string From;

    /// <summary>Double null-terminated destination path.</summary>
    public string To;

    public ushort Flags;

    [MarshalAs(UnmanagedType.Bool)]
    public bool AnyOperationsAborted;

    public nint NameMappings;
    public string? ProgressTitle;
}
