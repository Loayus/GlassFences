using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Threading;
using GlassFences.Interop;

namespace GlassFences.Services;

/// <summary>Raises an event when the user double-clicks an empty area of the desktop (not an icon, not a window).</summary>
internal sealed class DesktopDoubleClickWatcher : IDisposable
{
    private readonly Dispatcher _dispatcher;
    private readonly DoubleClickDetector _detector;
    private readonly LowLevelMouseHook _hook;

    public DesktopDoubleClickWatcher(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        _detector = new DoubleClickDetector(
            MouseHookNative.GetDoubleClickTime(),
            MouseHookNative.GetSystemMetrics(MouseHookNative.SmCxDoubleClick),
            MouseHookNative.GetSystemMetrics(MouseHookNative.SmCyDoubleClick));
        _hook = new LowLevelMouseHook(OnLeftButtonDown);
    }

    /// <summary>Raised on the UI thread.</summary>
    public event EventHandler? EmptyDesktopDoubleClicked;

    public void Dispose() => _hook.Dispose();

    /// <summary>Runs on the hook thread: only the cheap detection happens here, the rest is posted.</summary>
    private void OnLeftButtonDown(NativePoint point, uint time)
    {
        if (_detector.RegisterPress(point.X, point.Y, time))
        {
            _dispatcher.BeginInvoke(() => _ = CheckDoubleClickAsync(point));
        }
    }

    private async Task CheckDoubleClickAsync(NativePoint point)
    {
        if (!DesktopWindowLocator.IsDesktopWindow(User32.WindowFromPoint(point)))
        {
            return;
        }

        // UI Automation asks Explorer across processes: keep it off the UI thread.
        if (!await Task.Run(() => IsIconAt(point)))
        {
            EmptyDesktopDoubleClicked?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Returns true when a desktop icon (or its label) is under the point, or when that cannot be told.</summary>
    private static bool IsIconAt(NativePoint point)
    {
        try
        {
            var walker = TreeWalker.ControlViewWalker;
            for (var element = AutomationElement.FromPoint(new Point(point.X, point.Y));
                 element is not null && element.Current.ControlType != ControlType.List;
                 element = walker.GetParent(element))
            {
                if (element.Current.ControlType == ControlType.ListItem)
                {
                    return true;
                }
            }

            return false;
        }
        catch (Exception exception) when (exception is ElementNotAvailableException or COMException or InvalidOperationException)
        {
            // When unsure, do nothing: hiding everything by mistake is worse than missing a double click.
            return true;
        }
    }
}
