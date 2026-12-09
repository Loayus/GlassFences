namespace GlassFences.Models;

/// <summary>One file or sub-folder of a fence folder.</summary>
/// <param name="FullPath">Absolute path of the entry.</param>
/// <param name="DisplayName">Name shown under the icon (extension hidden like in Explorer).</param>
/// <param name="IsDirectory">True for a folder.</param>
/// <param name="Size">Size in bytes (0 for folders).</param>
/// <param name="LastWriteTime">Last modification date.</param>
public sealed record FolderEntry(string FullPath, string DisplayName, bool IsDirectory, long Size, DateTime LastWriteTime)
{
    /// <summary>Extension including the dot, lower case, or an empty string for folders.</summary>
    public string Extension => IsDirectory ? string.Empty : Path.GetExtension(FullPath).ToLowerInvariant();
}
