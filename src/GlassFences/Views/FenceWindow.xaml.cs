using System.Windows;
using System.Windows.Interop;
using GlassFences.Interop;
using GlassFences.Models;
using GlassFences.Services;

namespace GlassFences.Views;

/// <summary>
/// Borderless, per-pixel transparent window that renders one fence. The window is larger than the visible glass
/// surface by <see cref="ShadowMarginDip"/> on each side so the soft drop shadow has room to fade out.
/// </summary>
public partial class FenceWindow : Window
{
    /// <summary>Transparent margin around the glass surface, in device independent pixels.</summary>
    public const double ShadowMarginDip = 28;

    private const int WmMouseActivate = 0x0021;
    private const int MaNoActivate = 3;

    private HwndSource? _source;

    public FenceWindow()
    {
        InitializeComponent();
        ShadowMarginHost.Margin = new Thickness(ShadowMarginDip);
        SourceInitialized += OnSourceInitialized;
    }

    /// <summary>Raised when the user finished moving or resizing the fence.</summary>
    public event EventHandler? GlassBoundsCommitted;

    /// <summary>Native window handle (0 before the handle is created).</summary>
    public nint Handle => _source?.Handle ?? 0;

    /// <summary>Supplies the other fences and the snap distances when a move or a resize starts.</summary>
    internal Func<double, SnapContext>? SnapContextProvider { get; set; }

    /// <summary>DPI scale of the monitor the window currently lives on (1.0 = 96 DPI).</summary>
    internal double CurrentDpiScale => Handle == 0 ? 1.0 : Math.Max(1, User32.GetDpiForWindow(Handle)) / 96.0;

    /// <summary>Creates the native window without showing it, so it can be attached and positioned first.</summary>
    public nint EnsureHandle() => new WindowInteropHelper(this).EnsureHandle();

    /// <summary>Sets the fence title shown in the header.</summary>
    public void SetTitle(string title) => TitleText.Text = title;

    /// <summary>Moves and resizes the window so that its glass surface covers <paramref name="glassBounds"/>.</summary>
    public void ApplyGlassBounds(PixelRect glassBounds)
    {
        nint hwnd = EnsureHandle();
        var target = ToWindowRect(glassBounds, MonitorService.GetDpiScaleForRect(glassBounds));
        SetWindowRect(hwnd, target);

        // Crossing to a monitor with another DPI makes WPF apply its own suggested size: re-apply ours.
        if (User32.GetWindowRect(hwnd, out var actual)
            && (actual.Left != target.X || actual.Top != target.Y || actual.Width != target.Width || actual.Height != target.Height))
        {
            SetWindowRect(hwnd, ToWindowRect(glassBounds, CurrentDpiScale));
        }
    }

    /// <summary>Returns the bounds of the glass surface in physical screen pixels.</summary>
    public PixelRect GetGlassBounds()
    {
        if (Handle == 0 || !User32.GetWindowRect(Handle, out var rect))
        {
            return default;
        }

        return FromWindowRect(PixelRect.FromEdges(rect.Left, rect.Top, rect.Right, rect.Bottom), CurrentDpiScale);
    }

    private static PixelRect ToWindowRect(PixelRect glassBounds, double dpiScale)
    {
        int margin = (int)Math.Round(ShadowMarginDip * dpiScale);
        return glassBounds.Inflate(margin, margin);
    }

    private static PixelRect FromWindowRect(PixelRect windowRect, double dpiScale)
    {
        int margin = (int)Math.Round(ShadowMarginDip * dpiScale);
        return windowRect.Inflate(-margin, -margin);
    }

    private static void SetWindowRect(nint hwnd, PixelRect rect)
    {
        User32.SetWindowPos(hwnd, 0, rect.X, rect.Y, rect.Width, rect.Height, User32.SwpNoZOrder | User32.SwpNoActivate);
    }

    private void RaiseGlassBoundsCommitted()
    {
        DesktopAttacher.SendToBottom(Handle);
        GlassBoundsCommitted?.Invoke(this, EventArgs.Empty);
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        // PresentationSource.FromVisual is still null here when the handle is created by EnsureHandle.
        _source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        _source.AddHook(WndProc);

        // Tool windows never appear in Alt + Tab or in the taskbar.
        nint exStyle = User32.GetWindowLongPtr(_source.Handle, User32.GwlExStyle);
        User32.SetWindowLongPtr(_source.Handle, User32.GwlExStyle,
            (exStyle | User32.WsExToolWindow) & ~(nint)User32.WsExAppWindow);
    }

    private nint WndProc(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        switch (message)
        {
            case WmMouseActivate:
                // Clicking a fence must not activate it: activation would raise it above application windows.
                handled = true;
                return MaNoActivate;

            case User32.WmSysCommand:
                int command = (int)wParam & 0xFFF0;
                if (command is User32.ScMinimize or User32.ScMaximize)
                {
                    handled = true;
                }

                break;

            case User32.WmEnterSizeMove:
                BeginSnapSession();
                break;

            case User32.WmMoving:
                handled = SnapMovingRect(lParam);
                return handled ? 1 : 0;

            case User32.WmExitSizeMove:
                EndSnapSession();
                RaiseGlassBoundsCommitted();
                break;
        }

        return 0;
    }
}
