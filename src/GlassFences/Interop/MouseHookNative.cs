using System.Runtime.InteropServices;

namespace GlassFences.Interop;

/// <summary>Declarations for the low-level mouse hook and the message loop of its thread.</summary>
internal static class MouseHookNative
{
    public const int WhMouseLowLevel = 14;
    public const int WmLeftButtonDown = 0x0201;
    public const int WmQuit = 0x0012;
    public const int SmCxDoubleClick = 36;
    public const int SmCyDoubleClick = 37;

    /// <summary>Hook procedure signature (HOOKPROC).</summary>
    public delegate nint HookProc(int code, nint wParam, nint lParam);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern nint SetWindowsHookEx(int hookId, HookProc callback, nint module, uint threadId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool UnhookWindowsHookEx(nint hook);

    [DllImport("user32.dll")]
    public static extern nint CallNextHookEx(nint hook, int code, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    public static extern int GetMessage(out NativeMessage message, nint hwnd, uint filterMin, uint filterMax);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool PostThreadMessage(uint threadId, int message, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    public static extern uint GetDoubleClickTime();

    [DllImport("user32.dll")]
    public static extern int GetSystemMetrics(int index);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    public static extern nint GetModuleHandle(string? moduleName);

    [DllImport("kernel32.dll")]
    public static extern uint GetCurrentThreadId();
}

/// <summary>Win32 MSG.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeMessage
{
    public nint Hwnd;
    public int Message;
    public nint WParam;
    public nint LParam;
    public uint Time;
    public NativePoint Point;
}

/// <summary>Win32 MSLLHOOKSTRUCT.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct MouseLowLevelHookData
{
    public NativePoint Point;
    public uint MouseData;
    public uint Flags;
    public uint Time;
    public nint ExtraInfo;
}
