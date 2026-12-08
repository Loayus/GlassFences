using System.Runtime.InteropServices;

namespace GlassFences.Interop;

/// <summary>Interface identifiers used with the shell binding functions.</summary>
internal static class ShellIids
{
    public static readonly Guid ShellFolder = new("000214E6-0000-0000-C000-000000000046");
    public static readonly Guid ContextMenu = new("000214E4-0000-0000-C000-000000000046");
    public static readonly Guid DataObject = new("0000010E-0000-0000-C000-000000000046");
    public static readonly Guid ShellItemImageFactory = new("BCC18B79-BA16-442F-80C4-8A59C30C463B");
}

/// <summary>Win32 SIZE.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeSize
{
    public int Width;
    public int Height;
}

/// <summary>IShellItemImageFactory: thumbnails for images and documents, icons for everything else.</summary>
[ComImport]
[Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IShellItemImageFactory
{
    [PreserveSig]
    int GetImage(NativeSize size, int flags, out nint bitmap);
}

/// <summary>IShellFolder (only the members used here are called; the order must match the vtable).</summary>
[ComImport]
[Guid("000214E6-0000-0000-C000-000000000046")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IShellFolder
{
    void ParseDisplayName(nint hwnd, nint bindContext, [MarshalAs(UnmanagedType.LPWStr)] string displayName,
        ref uint eaten, out nint pidl, ref uint attributes);

    void EnumObjects(nint hwnd, int flags, out nint enumIdList);

    void BindToObject(nint pidl, nint bindContext, [In] ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object result);

    void BindToStorage(nint pidl, nint bindContext, [In] ref Guid riid, out nint result);

    [PreserveSig]
    int CompareIDs(nint lParam, nint pidl1, nint pidl2);

    void CreateViewObject(nint hwndOwner, [In] ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object result);

    void GetAttributesOf(uint count, [MarshalAs(UnmanagedType.LPArray)] nint[] pidls, ref uint attributes);

    void GetUIObjectOf(nint hwndOwner, uint count, [MarshalAs(UnmanagedType.LPArray)] nint[] pidls,
        [In] ref Guid riid, nint reserved, [MarshalAs(UnmanagedType.Interface)] out object result);

    void GetDisplayNameOf(nint pidl, uint flags, nint name);

    void SetNameOf(nint hwnd, nint pidl, [MarshalAs(UnmanagedType.LPWStr)] string name, uint flags, out nint newPidl);
}

/// <summary>Win32 CMINVOKECOMMANDINFOEX.</summary>
[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct CmInvokeCommandInfoEx
{
    public int Size;
    public uint Mask;
    public nint Hwnd;
    public nint Verb;

    [MarshalAs(UnmanagedType.LPStr)]
    public string? Parameters;

    [MarshalAs(UnmanagedType.LPStr)]
    public string? Directory;

    public int Show;
    public uint HotKey;
    public nint Icon;

    [MarshalAs(UnmanagedType.LPStr)]
    public string? Title;

    public nint VerbW;

    [MarshalAs(UnmanagedType.LPWStr)]
    public string? ParametersW;

    [MarshalAs(UnmanagedType.LPWStr)]
    public string? DirectoryW;

    [MarshalAs(UnmanagedType.LPWStr)]
    public string? TitleW;

    public NativePoint InvokePoint;
}

/// <summary>IContextMenu: the Explorer context menu of one or more items.</summary>
[ComImport]
[Guid("000214E4-0000-0000-C000-000000000046")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IContextMenu
{
    [PreserveSig]
    int QueryContextMenu(nint menu, uint indexMenu, uint firstCommandId, uint lastCommandId, uint flags);

    [PreserveSig]
    int InvokeCommand(ref CmInvokeCommandInfoEx info);

    [PreserveSig]
    int GetCommandString(nuint commandId, uint type, nint reserved, nint name, uint maxChars);
}

/// <summary>IContextMenu2: adds owner-drawn and dynamic sub-menu support ("Send to", "Open with").</summary>
[ComImport]
[Guid("000214F4-0000-0000-C000-000000000046")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IContextMenu2
{
    [PreserveSig]
    int QueryContextMenu(nint menu, uint indexMenu, uint firstCommandId, uint lastCommandId, uint flags);

    [PreserveSig]
    int InvokeCommand(ref CmInvokeCommandInfoEx info);

    [PreserveSig]
    int GetCommandString(nuint commandId, uint type, nint reserved, nint name, uint maxChars);

    [PreserveSig]
    int HandleMenuMsg(int message, nint wParam, nint lParam);
}

/// <summary>IContextMenu3: adds keyboard accelerators handling for owner-drawn items.</summary>
[ComImport]
[Guid("BCFCE0A0-EC17-11D0-8D10-00A0C90F2719")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IContextMenu3
{
    [PreserveSig]
    int QueryContextMenu(nint menu, uint indexMenu, uint firstCommandId, uint lastCommandId, uint flags);

    [PreserveSig]
    int InvokeCommand(ref CmInvokeCommandInfoEx info);

    [PreserveSig]
    int GetCommandString(nuint commandId, uint type, nint reserved, nint name, uint maxChars);

    [PreserveSig]
    int HandleMenuMsg(int message, nint wParam, nint lParam);

    [PreserveSig]
    int HandleMenuMsg2(int message, nint wParam, nint lParam, out nint result);
}
