using GlassFences.Interop;
using Microsoft.Win32;

namespace GlassFences.Services;

/// <summary>
/// Shows or hides the desktop icons by hiding the list view that draws them. Unlike the Explorer "Show desktop
/// icons" option, this is not persisted: an Explorer restart shows the icons again.
/// </summary>
internal static class DesktopIcons
{
    private const string AdvancedKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

    /// <summary>Shows or hides the icons. Does nothing when the desktop cannot be found.</summary>
    public static void SetVisible(bool isVisible)
    {
        nint listView = DesktopWindowLocator.FindDesktopListView();
        if (listView != 0)
        {
            User32.ShowWindow(listView, isVisible ? User32.SwShowNoActivate : User32.SwHide);
        }
    }

    /// <summary>
    /// Shows icons left hidden by a previous run that did not exit normally, unless the user hid them on purpose
    /// with the Explorer option.
    /// </summary>
    public static void RestoreIfLeftHidden()
    {
        nint listView = DesktopWindowLocator.FindDesktopListView();
        if (listView == 0 || User32.IsWindowVisible(listView))
        {
            return;
        }

        using var key = Registry.CurrentUser.OpenSubKey(AdvancedKeyPath);
        if (key?.GetValue("HideIcons") is not 1)
        {
            User32.ShowWindow(listView, User32.SwShowNoActivate);
        }
    }
}
