using GlassFences.Interop;

namespace GlassFences.Services;

/// <summary>
/// Keeps fence windows glued to the desktop. Each window is owned by the top-level window that hosts the desktop
/// icons: owned windows always stay just above their owner, so fences sit under every application window and
/// follow the desktop when "Show desktop" (Win + D) brings it to the front.
/// </summary>
internal sealed class DesktopAttacher
{
    private readonly HashSet<nint> _windows = new();
    private nint _host;

    /// <summary>Raised after the desktop host changed (Explorer restart or wallpaper transition) and windows were re-attached.</summary>
    public event EventHandler? HostChanged;

    /// <summary>Current desktop host window, or 0 when Explorer is not available.</summary>
    public nint Host => _host;

    /// <summary>Attaches <paramref name="hwnd"/> to the desktop and pushes it to the bottom of the z-order.</summary>
    public void Attach(nint hwnd)
    {
        if (_host == 0 || !User32.IsWindow(_host))
        {
            _host = DesktopWindowLocator.FindShellViewHost();
        }

        _windows.Add(hwnd);
        ApplyOwner(hwnd);
        SendToBottom(hwnd);
    }

    /// <summary>Stops tracking a window (it is about to be destroyed).</summary>
    public void Detach(nint hwnd) => _windows.Remove(hwnd);

    /// <summary>
    /// Re-resolves the desktop host and re-attaches every window when it changed.
    /// Cheap enough to be called periodically. Returns true when the host changed.
    /// </summary>
    public bool Refresh()
    {
        nint host = DesktopWindowLocator.FindShellViewHost();
        if (host == _host && host != 0 && User32.IsWindow(host))
        {
            return false;
        }

        _host = host;
        foreach (nint hwnd in _windows.Where(User32.IsWindow).ToList())
        {
            ApplyOwner(hwnd);
            SendToBottom(hwnd);
        }

        HostChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>Places the window at the bottom of the z-order, which for an owned window means just above the desktop.</summary>
    public static void SendToBottom(nint hwnd)
    {
        User32.SetWindowPos(hwnd, User32.HwndBottom, 0, 0, 0, 0,
            User32.SwpNoMove | User32.SwpNoSize | User32.SwpNoActivate | User32.SwpNoOwnerZOrder);
    }

    private void ApplyOwner(nint hwnd)
    {
        if (_host != 0)
        {
            User32.SetWindowLongPtr(hwnd, User32.GwlpHwndParent, _host);
        }
    }
}
