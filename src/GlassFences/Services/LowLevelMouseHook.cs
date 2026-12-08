using System.Runtime.InteropServices;
using GlassFences.Interop;

namespace GlassFences.Services;

/// <summary>
/// Observes left button presses anywhere on the screen without consuming them. The hook lives on its own thread
/// with its own message loop: Windows silently removes low-level hooks whose thread is slow to answer, which could
/// happen on the UI thread during a long operation.
/// </summary>
internal sealed class LowLevelMouseHook : IDisposable
{
    private readonly Action<NativePoint, uint> _onLeftButtonDown;
    private readonly Thread _thread;
    private readonly ManualResetEventSlim _started = new();
    private MouseHookNative.HookProc? _callback;
    private uint _threadId;

    /// <param name="onLeftButtonDown">
    /// Called on the hook thread with the screen point and the time of each press. It must return quickly.
    /// </param>
    public LowLevelMouseHook(Action<NativePoint, uint> onLeftButtonDown)
    {
        _onLeftButtonDown = onLeftButtonDown;
        _thread = new Thread(Run) { IsBackground = true, Name = "GlassFences mouse hook" };
        _thread.Start();
        _started.Wait();
    }

    /// <summary>True while the hook thread is alive (the hook is installed).</summary>
    internal bool IsRunning => _thread.IsAlive;

    public void Dispose()
    {
        if (_threadId != 0)
        {
            MouseHookNative.PostThreadMessage(_threadId, MouseHookNative.WmQuit, 0, 0);
            _thread.Join(TimeSpan.FromSeconds(2));
        }

        _started.Dispose();
    }

    private void Run()
    {
        _threadId = MouseHookNative.GetCurrentThreadId();

        // The delegate must stay referenced for as long as the hook is installed.
        _callback = OnHook;
        nint hook = MouseHookNative.SetWindowsHookEx(MouseHookNative.WhMouseLowLevel, _callback, MouseHookNative.GetModuleHandle(null), 0);
        if (hook == 0)
        {
            ErrorLog.Write("Installing the mouse hook", new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()));
            _threadId = 0;
            _started.Set();
            return;
        }

        _started.Set();
        while (MouseHookNative.GetMessage(out _, 0, 0, 0) > 0)
        {
            // Low-level hooks are called from this loop; there is nothing else to dispatch.
        }

        MouseHookNative.UnhookWindowsHookEx(hook);
    }

    private nint OnHook(int code, nint wParam, nint lParam)
    {
        if (code >= 0 && wParam == MouseHookNative.WmLeftButtonDown)
        {
            var data = Marshal.PtrToStructure<MouseLowLevelHookData>(lParam);
            try
            {
                _onLeftButtonDown(data.Point, data.Time);
            }
            catch (Exception exception)
            {
                // An exception must never cross the native callback boundary.
                ErrorLog.Write("Handling a mouse press", exception);
            }
        }

        return MouseHookNative.CallNextHookEx(0, code, wParam, lParam);
    }
}
