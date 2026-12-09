using GlassFences.Interop;
using GlassFences.Models;

namespace GlassFences.Services;

/// <summary>Lists the visible content of a folder, sorted like Explorer (folders first, natural name order).</summary>
internal static class FolderEnumerator
{
    private static readonly EnumerationOptions Options = new()
    {
        AttributesToSkip = FileAttributes.Hidden | FileAttributes.System,
        IgnoreInaccessible = true,
        RecurseSubdirectories = false,
    };

    /// <summary>Folders first, then names compared like Explorer ("2" before "10").</summary>
    public static readonly IComparer<FolderEntry> DefaultComparer = Comparer<FolderEntry>.Create((first, second) =>
    {
        if (first.IsDirectory != second.IsDirectory)
        {
            return first.IsDirectory ? -1 : 1;
        }

        return Shlwapi.StrCmpLogicalW(first.DisplayName, second.DisplayName);
    });

    /// <summary>Enumerates <paramref name="folderPath"/>. Throws <see cref="DirectoryNotFoundException"/> when it is missing.</summary>
    public static List<FolderEntry> Enumerate(string folderPath)
    {
        bool isExtensionHidden = DisplayNameFormatter.IsExtensionHiddenInExplorer();
        var entries = new DirectoryInfo(folderPath)
            .EnumerateFileSystemInfos("*", Options)
            .Select(info =>
            {
                bool isDirectory = info is DirectoryInfo;
                return new FolderEntry(
                    info.FullName,
                    DisplayNameFormatter.Format(info.Name, isDirectory, isExtensionHidden),
                    isDirectory,
                    info is FileInfo file ? file.Length : 0,
                    info.LastWriteTime);
            })
            .ToList();

        entries.Sort(DefaultComparer);
        return entries;
    }
}
