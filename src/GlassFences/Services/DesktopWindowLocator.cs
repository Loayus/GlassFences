using GlassFences.Interop;

namespace GlassFences.Services;

/// <summary>
/// Locates the windows of the Explorer desktop. Depending on the Windows build and on wallpaper transitions,
/// the icon view (<c>SHELLDLL_DefView</c>) lives either in <c>Progman</c> or in a sibling <c>WorkerW</c>.
/// </summary>
internal static class DesktopWindowLocator
{
    private const string ProgmanClass = "Progman";
    private const string WorkerWClass = "WorkerW";
    private const string ShellViewClass = "SHELLDLL_DefView";
    private const string ListViewClass = "SysListView32";

    /// <summary>Returns the top-level window that hosts the desktop icon view, or 0 when Explorer is not running.</summary>
    public static nint FindShellViewHost()
    {
        nint progman = User32.FindWindow(ProgmanClass, null);
        if (progman != 0 && User32.FindWindowEx(progman, 0, ShellViewClass, null) != 0)
        {
            return progman;
        }

        nint host = 0;
        User32.EnumWindows((hwnd, _) =>
        {
            if (User32.FindWindowEx(hwnd, 0, ShellViewClass, null) != 0)
            {
                host = hwnd;
                return false;
            }

            return true;
        }, 0);

        return host != 0 ? host : progman;
    }

    /// <summary>Returns the <c>SHELLDLL_DefView</c> window of the desktop, or 0.</summary>
    public static nint FindShellView()
    {
        nint host = FindShellViewHost();
        return host == 0 ? 0 : User32.FindWindowEx(host, 0, ShellViewClass, null);
    }

    /// <summary>Returns the list view that draws the desktop icons, or 0.</summary>
    public static nint FindDesktopListView()
    {
        nint shellView = FindShellView();
        return shellView == 0 ? 0 : User32.FindWindowEx(shellView, 0, ListViewClass, null);
    }

    /// <summary>Returns true when <paramref name="hwnd"/> belongs to the desktop (icons, icon view or wallpaper).</summary>
    public static bool IsDesktopWindow(nint hwnd)
    {
        if (hwnd == 0)
        {
            return false;
        }

        string className = User32.GetClassName(hwnd);
        if (className is ShellViewClass)
        {
            return true;
        }

        if (className is ListViewClass)
        {
            return User32.GetClassName(User32.GetAncestor(hwnd, 1 /* GA_PARENT */)) == ShellViewClass;
        }

        nint root = User32.GetAncestor(hwnd, User32.GaRoot);
        string rootClass = User32.GetClassName(root);
        return rootClass is ProgmanClass || (rootClass is WorkerWClass && root == hwnd);
    }
}
