using System.Runtime.InteropServices;
using System.Windows.Interop;
using GlassFences.Interop;

namespace GlassFences.Services;

/// <summary>
/// Hidden top-level window that receives system broadcasts: Explorer restarts (<c>TaskbarCreated</c>),
/// setting changes (theme, wallpaper), display changes, and commands sent by a second instance.
/// </summary>
internal sealed class ShellMessageWindow : IDisposable
{
    private readonly HwndSource _source;
    private readonly int _taskbarCreatedMessage;

    public ShellMessageWindow(string windowTitle)
    {
        var parameters = new HwndSourceParameters(windowTitle)
        {
            WindowStyle = User32.WsPopup,
            ExtendedWindowStyle = User32.WsExToolWindow,
            Width = 0,
            Height = 0,
        };
        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);
        _taskbarCreatedMessage = User32.RegisterWindowMessage("TaskbarCreated");
    }

    /// <summary>Raised when Explorer (and therefore the desktop) has been restarted.</summary>
    public event EventHandler? ShellRestarted;

    /// <summary>Raised on WM_SETTINGCHANGE; the argument is the changed area (for example "ImmersiveColorSet"), if any.</summary>
    public event EventHandler<string?>? SettingChanged;

    /// <summary>Raised on WM_SETTINGCHANGE caused by a wallpaper change.</summary>
    public event EventHandler? WallpaperChanged;

    /// <summary>Raised when the resolution or the set of monitors changes.</summary>
    public event EventHandler? DisplayChanged;

    /// <summary>Raised when another instance forwards a command line command.</summary>
    public event EventHandler<string>? CommandReceived;

    public nint Handle => _source.Handle;

    public void Dispose()
    {
        _source.RemoveHook(WndProc);
        _source.Dispose();
    }

    private nint WndProc(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        const int SpiSetDeskWallpaper = 0x0014;

        if (message == _taskbarCreatedMessage)
        {
            ShellRestarted?.Invoke(this, EventArgs.Empty);
            return 0;
        }

        switch (message)
        {
            case User32.WmSettingChange:
                if (wParam == SpiSetDeskWallpaper)
                {
                    WallpaperChanged?.Invoke(this, EventArgs.Empty);
                }

                SettingChanged?.Invoke(this, lParam != 0 ? Marshal.PtrToStringUni(lParam) : null);
                break;

            case User32.WmDisplayChange:
                DisplayChanged?.Invoke(this, EventArgs.Empty);
                break;

            case User32.WmCopyData:
                var data = Marshal.PtrToStructure<CopyDataStruct>(lParam);
                if (data.DataPointer != 0 && data.DataLength > 0)
                {
                    string command = Marshal.PtrToStringUni(data.DataPointer, data.DataLength / sizeof(char));
                    CommandReceived?.Invoke(this, command);
                }

                handled = true;
                return 1;
        }

        return 0;
    }
}
