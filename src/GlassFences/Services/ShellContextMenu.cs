using System.Runtime.InteropServices;
using System.Windows.Interop;
using GlassFences.Interop;

namespace GlassFences.Services;

/// <summary>
/// Shows the genuine Explorer context menu (with every shell extension: "Open with", "Send to", 7-Zip...)
/// for fence items or for the background of a fence folder.
/// </summary>
internal sealed class ShellContextMenu : IDisposable
{
    /// <summary>Canonical verb of the "Rename" command, which needs a view and is therefore handled by the caller.</summary>
    public const string RenameVerb = "rename";

    private const uint FirstCommandId = 1;
    private const uint LastCommandId = 0x7FFF;
    private const uint CmfNormal = 0x0;
    private const uint CmfCanRename = 0x10;
    private const uint CmfExtendedVerbs = 0x100;
    private const uint GcsVerbW = 0x4;
    private const uint CmicMaskNoAsync = 0x100;
    private const uint CmicMaskUnicode = 0x4000;
    private const uint CmicMaskShiftDown = 0x10000000;
    private const uint CmicMaskPtInvoke = 0x20000000;
    private const uint CmicMaskControlDown = 0x40000000;
    private const int SwShowNormal = 1;

    private readonly HwndSource _menuHost;
    private IContextMenu2? _activeMenu2;
    private IContextMenu3? _activeMenu3;

    public ShellContextMenu()
    {
        // Menus are owned by a hidden window so that showing one never activates (and raises) a fence.
        _menuHost = new HwndSource(new HwndSourceParameters("GlassFences.ShellMenuHost")
        {
            WindowStyle = User32.WsPopup,
            ExtendedWindowStyle = User32.WsExToolWindow,
            Width = 0,
            Height = 0,
        });
        _menuHost.AddHook(WndProc);
    }

    /// <summary>
    /// Shows the menu of <paramref name="paths"/> (all in the same folder) at <paramref name="screenPoint"/>.
    /// Returns <see cref="RenameVerb"/> when the user chose "Rename", otherwise null (the shell ran the command).
    /// </summary>
    public string? ShowForItems(IReadOnlyList<string> paths, NativePoint screenPoint)
    {
        using var selection = ShellItemSelection.Create(paths);
        if (selection is null)
        {
            return null;
        }

        var menu = (IContextMenu)selection.GetUIObject(_menuHost.Handle, ShellIids.ContextMenu);
        return Show(menu, screenPoint, CmfNormal | CmfCanRename, Path.GetDirectoryName(paths[0]));
    }

    /// <summary>Shows the menu of the folder background ("New", "Paste", "Properties"...).</summary>
    public void ShowForFolderBackground(string folderPath, NativePoint screenPoint)
    {
        if (Shell32.SHParseDisplayName(folderPath, 0, out nint pidl, 0, out _) != 0)
        {
            return;
        }

        try
        {
            if (Shell32.SHBindToObject(0, pidl, 0, ShellIids.ShellFolder, out object folderObject) != 0)
            {
                return;
            }

            var folder = (IShellFolder)folderObject;
            try
            {
                var interfaceId = ShellIids.ContextMenu;
                folder.CreateViewObject(_menuHost.Handle, ref interfaceId, out object menuObject);
                Show((IContextMenu)menuObject, screenPoint, CmfNormal, folderPath);
            }
            finally
            {
                Marshal.ReleaseComObject(folder);
            }
        }
        finally
        {
            Shell32.ILFree(pidl);
        }
    }

    public void Dispose()
    {
        _menuHost.RemoveHook(WndProc);
        _menuHost.Dispose();
    }

    private string? Show(IContextMenu menu, NativePoint screenPoint, uint flags, string? workingDirectory)
    {
        nint popup = User32.CreatePopupMenu();
        try
        {
            if (User32.IsKeyDown(User32.VkShift))
            {
                flags |= CmfExtendedVerbs;
            }

            if (menu.QueryContextMenu(popup, 0, FirstCommandId, LastCommandId, flags) < 0)
            {
                return null;
            }

            _activeMenu2 = menu as IContextMenu2;
            _activeMenu3 = menu as IContextMenu3;

            // Required for the menu to close when the user clicks elsewhere (KB135788).
            User32.SetForegroundWindow(_menuHost.Handle);
            int command = User32.TrackPopupMenuEx(popup, User32.TpmReturnCommand | User32.TpmRightButton,
                screenPoint.X, screenPoint.Y, _menuHost.Handle, 0);
            User32.PostMessage(_menuHost.Handle, User32.WmNull, 0, 0);

            if (command <= 0)
            {
                return null;
            }

            uint offset = (uint)command - FirstCommandId;
            if (string.Equals(GetVerb(menu, offset), RenameVerb, StringComparison.OrdinalIgnoreCase))
            {
                return RenameVerb;
            }

            Invoke(menu, offset, screenPoint, workingDirectory);
            return null;
        }
        finally
        {
            _activeMenu2 = null;
            _activeMenu3 = null;
            User32.DestroyMenu(popup);
            Marshal.ReleaseComObject(menu);
        }
    }

    private void Invoke(IContextMenu menu, uint offset, NativePoint screenPoint, string? workingDirectory)
    {
        uint mask = CmicMaskUnicode | CmicMaskPtInvoke | CmicMaskNoAsync;
        if (User32.IsKeyDown(User32.VkShift))
        {
            mask |= CmicMaskShiftDown;
        }

        if (User32.IsKeyDown(User32.VkControl))
        {
            mask |= CmicMaskControlDown;
        }

        var info = new CmInvokeCommandInfoEx
        {
            Size = Marshal.SizeOf<CmInvokeCommandInfoEx>(),
            Mask = mask,
            Hwnd = _menuHost.Handle,
            Verb = (nint)offset,
            VerbW = (nint)offset,
            Directory = workingDirectory,
            DirectoryW = workingDirectory,
            Show = SwShowNormal,
            InvokePoint = screenPoint,
        };

        int result = menu.InvokeCommand(ref info);
        if (result < 0)
        {
            ErrorLog.Write("Invoking shell command", Marshal.GetExceptionForHR(result) ?? new COMException(null, result));
        }
    }

    private static string? GetVerb(IContextMenu menu, uint offset)
    {
        const int MaxChars = 256;
        nint buffer = Marshal.AllocHGlobal(MaxChars * sizeof(char));
        try
        {
            Marshal.WriteInt16(buffer, 0);
            return menu.GetCommandString(offset, GcsVerbW, 0, buffer, MaxChars) >= 0
                ? Marshal.PtrToStringUni(buffer)
                : null;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>Forwards owner-draw and sub-menu messages so "Send to" or "Open with" get populated.</summary>
    private nint WndProc(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message is not (User32.WmInitMenuPopup or User32.WmDrawItem or User32.WmMeasureItem or User32.WmMenuChar))
        {
            return 0;
        }

        if (_activeMenu3 is not null && _activeMenu3.HandleMenuMsg2(message, wParam, lParam, out nint result) >= 0)
        {
            handled = true;
            return result;
        }

        if (_activeMenu2 is not null && _activeMenu2.HandleMenuMsg(message, wParam, lParam) >= 0)
        {
            handled = true;
            return message == User32.WmInitMenuPopup ? 0 : 1;
        }

        return 0;
    }
}
