using System.Windows;

namespace GlassFences.Services;

/// <summary>Chooses between move and copy for files dropped on a fence, with the same rules as Explorer.</summary>
internal static class DropEffectResolver
{
    /// <summary>
    /// Ctrl forces a copy, Shift forces a move; otherwise files are moved within a volume and copied across volumes.
    /// Returns <see cref="DragDropEffects.None"/> when every source already lives in the destination or when a folder
    /// would be dropped into itself.
    /// </summary>
    public static DragDropEffects Resolve(
        IReadOnlyList<string> sources, string destinationFolder, bool isControlDown, bool isShiftDown, DragDropEffects allowedEffects)
    {
        if (sources.Count == 0 || string.IsNullOrWhiteSpace(destinationFolder))
        {
            return DragDropEffects.None;
        }

        if (sources.Any(source => IsSameOrInside(destinationFolder, source)) || sources.All(source => IsDirectChild(source, destinationFolder)))
        {
            return DragDropEffects.None;
        }

        var wanted = isControlDown ? DragDropEffects.Copy
            : isShiftDown ? DragDropEffects.Move
            : IsSameVolume(sources[0], destinationFolder) ? DragDropEffects.Move : DragDropEffects.Copy;

        if (allowedEffects.HasFlag(wanted))
        {
            return wanted;
        }

        return allowedEffects.HasFlag(DragDropEffects.Copy) ? DragDropEffects.Copy
            : allowedEffects.HasFlag(DragDropEffects.Move) ? DragDropEffects.Move
            : DragDropEffects.None;
    }

    /// <summary>Returns true when <paramref name="path"/> sits directly in <paramref name="folder"/>.</summary>
    public static bool IsDirectChild(string path, string folder) =>
        string.Equals(Normalize(Path.GetDirectoryName(path) ?? string.Empty), Normalize(folder), StringComparison.OrdinalIgnoreCase);

    private static bool IsSameOrInside(string path, string folder)
    {
        string normalizedPath = Normalize(path);
        string normalizedFolder = Normalize(folder);
        return string.Equals(normalizedPath, normalizedFolder, StringComparison.OrdinalIgnoreCase)
            || normalizedPath.StartsWith(normalizedFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsSameVolume(string first, string second) =>
        string.Equals(Path.GetPathRoot(first), Path.GetPathRoot(second), StringComparison.OrdinalIgnoreCase);

    private static string Normalize(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
}
