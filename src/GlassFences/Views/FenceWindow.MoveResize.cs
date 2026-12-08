using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using GlassFences.Interop;
using GlassFences.Models;
using GlassFences.Services;

namespace GlassFences.Views;

/// <summary>Moving (native move loop with magnetism) and resizing (custom handles with magnetism).</summary>
internal partial class FenceWindow
{
    private const double MinimumWidthDip = 160;
    private const double MinimumHeightDip = 96;

    private SnapContext? _snapContext;
    private ResizeEdges _resizeEdges;
    private NativePoint _resizeStartCursor;
    private PixelRect _resizeStartBounds;

    private void OnTitleBarMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 1)
        {
            // Runs the native move loop; WM_MOVING lets us apply the magnetism.
            DragMove();
            e.Handled = true;
        }
        else if (e.ClickCount == 2)
        {
            ToggleRollUp();
            e.Handled = true;
        }
    }

    private void BeginSnapSession() => _snapContext = _host.GetSnapContext(ViewModel.Id, CurrentDpiScale);

    private void EndSnapSession() => _snapContext = null;

    /// <summary>Adjusts the window rectangle proposed by the move loop. Holding Alt disables the magnetism.</summary>
    private bool SnapMovingRect(nint rectPointer)
    {
        if (_snapContext is not { IsEnabled: true } context || User32.IsKeyDown(User32.VkMenu))
        {
            return false;
        }

        var proposed = Marshal.PtrToStructure<NativeRect>(rectPointer);
        double dpiScale = CurrentDpiScale;
        var glass = FromWindowRect(PixelRect.FromEdges(proposed.Left, proposed.Top, proposed.Right, proposed.Bottom), dpiScale);
        var snapped = ToWindowRect(SnapEngine.SnapMove(glass, context.Others, context.WorkAreas, context.Options), dpiScale);

        Marshal.StructureToPtr(
            new NativeRect { Left = snapped.X, Top = snapped.Y, Right = snapped.Right, Bottom = snapped.Bottom },
            rectPointer, fDeleteOld: false);
        return true;
    }

    private void OnResizeHandleMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not FrameworkElement { Tag: string tag } handle
            || !Enum.TryParse(tag, out ResizeEdges edges))
        {
            return;
        }

        User32.GetCursorPos(out _resizeStartCursor);
        _resizeStartBounds = GetGlassBounds();
        _resizeEdges = edges;
        BeginSnapSession();
        handle.CaptureMouse();
        e.Handled = true;
    }

    private void OnResizeHandleMouseMove(object sender, MouseEventArgs e)
    {
        if (_resizeEdges == ResizeEdges.None)
        {
            return;
        }

        User32.GetCursorPos(out var cursor);
        int dx = cursor.X - _resizeStartCursor.X;
        int dy = cursor.Y - _resizeStartCursor.Y;
        var start = _resizeStartBounds;

        int left = start.X + (_resizeEdges.HasFlag(ResizeEdges.Left) ? dx : 0);
        int top = start.Y + (_resizeEdges.HasFlag(ResizeEdges.Top) ? dy : 0);
        int right = start.Right + (_resizeEdges.HasFlag(ResizeEdges.Right) ? dx : 0);
        int bottom = start.Bottom + (_resizeEdges.HasFlag(ResizeEdges.Bottom) ? dy : 0);
        var proposed = PixelRect.FromEdges(left, top, right, bottom);

        double dpiScale = CurrentDpiScale;
        int minWidth = (int)(MinimumWidthDip * dpiScale);
        int minHeight = (int)(MinimumHeightDip * dpiScale);
        bool isSnapping = _snapContext is { IsEnabled: true } && !User32.IsKeyDown(User32.VkMenu);
        var context = _snapContext ?? new SnapContext(false, Array.Empty<PixelRect>(), Array.Empty<PixelRect>(), default);
        var options = isSnapping ? context.Options : new SnapOptions(0, 0, context.Options.Gap);

        ApplyGlassBounds(SnapEngine.SnapResize(proposed, _resizeEdges, context.Others, context.WorkAreas, options, minWidth, minHeight));
    }

    private void OnResizeHandleMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is UIElement handle && handle.IsMouseCaptured)
        {
            handle.ReleaseMouseCapture();
        }
    }

    private void OnResizeHandleLostMouseCapture(object sender, MouseEventArgs e)
    {
        if (_resizeEdges == ResizeEdges.None)
        {
            return;
        }

        _resizeEdges = ResizeEdges.None;
        EndSnapSession();
        CommitGlassBounds();
    }
}
