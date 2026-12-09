using Microsoft.Win32;

namespace GlassFences.Services;

/// <summary>
/// Adds "Nouvelle fence" to the right-click menu of the desktop background through a per-user static verb
/// (no shell extension, no administrator rights). On Windows 11 it is listed under "Show more options".
/// </summary>
internal static class DesktopContextMenuRegistration
{
    private const string VerbKeyPath = @"Software\Classes\DesktopBackground\Shell\GlassFences.NewFence";

    /// <summary>Creates or refreshes the verb so that it launches <paramref name="executablePath"/>.</summary>
    public static void Register(string executablePath)
    {
        using var verbKey = Registry.CurrentUser.CreateSubKey(VerbKeyPath);
        verbKey.SetValue("MUIVerb", "Nouvelle fence");
        verbKey.SetValue("Icon", $"\"{executablePath}\",0");
        using var commandKey = verbKey.CreateSubKey("command");
        commandKey.SetValue(string.Empty, $"\"{executablePath}\" --{CommandLineOptions.NewFenceCommand}");
    }

    /// <summary>Removes the verb if present.</summary>
    public static void Unregister() => Registry.CurrentUser.DeleteSubKeyTree(VerbKeyPath, throwOnMissingSubKey: false);
}
