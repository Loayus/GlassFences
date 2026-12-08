using Microsoft.Win32;

namespace GlassFences.Services;

/// <summary>Formats file names the way Explorer shows them.</summary>
internal static class DisplayNameFormatter
{
    private static readonly HashSet<string> AlwaysHiddenExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".lnk", ".url", ".pif", ".appref-ms",
    };

    /// <summary>Reads the Explorer option "Hide extensions for known file types" (on by default).</summary>
    public static bool IsExtensionHiddenInExplorer()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced");
        return key?.GetValue("HideFileExt") is not int value || value != 0;
    }

    /// <summary>Returns the name to display for a file or folder.</summary>
    public static string Format(string fileName, bool isDirectory, bool isExtensionHidden)
    {
        if (isDirectory)
        {
            return fileName;
        }

        string extension = Path.GetExtension(fileName);
        string nameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
        if (extension.Length == 0 || nameWithoutExtension.Length == 0)
        {
            return fileName;
        }

        return isExtensionHidden || AlwaysHiddenExtensions.Contains(extension) ? nameWithoutExtension : fileName;
    }
}
