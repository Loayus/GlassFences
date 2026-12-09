using System.ComponentModel;
using System.Diagnostics;

namespace GlassFences.Services;

/// <summary>Opens files and folders exactly like a double-click in Explorer.</summary>
internal static class ShellLauncher
{
    /// <summary>Opens <paramref name="path"/> with its default program (Explorer for folders).</summary>
    public static void Open(string path, nint ownerHwnd)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path)
            {
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(path) ?? string.Empty,

                // Lets the shell show its own dialog ("How do you want to open this file?", missing target...).
                ErrorDialog = true,
                ErrorDialogParentHandle = ownerHwnd,
            });
        }
        catch (Win32Exception exception)
        {
            // The shell already told the user; only keep a trace.
            ErrorLog.Write($"Opening '{path}'", exception);
        }
    }
}
