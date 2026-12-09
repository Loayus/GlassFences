using GlassFences.Models;

namespace GlassFences.Services;

/// <summary>
/// Moves the folders that earlier versions created for fences in <see cref="AppPaths.LegacyFencesRoot" /> to the
/// desktop, where new fences now get theirs. Nothing is copied or deleted: a folder that cannot be moved (in use, or on
/// another drive than the desktop) stays where it is, and its fence keeps working.
/// </summary>
internal static class FenceFolderMigration
{
    /// <summary>
    /// Returns where to move each distinct, existing folder of <paramref name="folders"/> that lies directly in
    /// <paramref name="legacyRoot"/>: the same name in <paramref name="newRoot"/>, or "name (2)"... when it is taken.
    /// </summary>
    public static IReadOnlyList<(string Source, string Target)> Plan(
        IEnumerable<string> folders, string legacyRoot, string newRoot, Func<string, bool> exists)
    {
        var moves = new List<(string Source, string Target)>();
        var takenTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string folder in folders.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!IsDirectlyIn(folder, legacyRoot) || !exists(folder))
            {
                continue;
            }

            string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));
            string target = FenceNaming.GetAvailablePath(newRoot, name, path => exists(path) || takenTargets.Contains(path));
            takenTargets.Add(target);
            moves.Add((folder, target));
        }

        return moves;
    }

    /// <summary>
    /// Moves the folders of the fences of <paramref name="config"/> from <paramref name="legacyRoot"/> to
    /// <paramref name="newRoot"/> and points the fences at their new place. Does nothing when the user chose the
    /// folder of the fences. Returns true when the configuration changed.
    /// </summary>
    public static bool Run(AppConfig config, string legacyRoot, string newRoot)
    {
        if (config.Settings.FencesRootFolder is not null)
        {
            return false;
        }

        bool hasMoved = false;
        var plan = Plan(config.Fences.Select(fence => fence.FolderPath), legacyRoot, newRoot,
            path => Directory.Exists(path) || File.Exists(path));
        foreach (var (source, target) in plan)
        {
            try
            {
                Directory.Move(source, target);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                ErrorLog.Write($"Moving fence folder '{source}' to '{target}'", exception);
                continue;
            }

            foreach (var fence in config.Fences.Where(fence => string.Equals(fence.FolderPath, source, StringComparison.OrdinalIgnoreCase)))
            {
                fence.FolderPath = target;
            }

            hasMoved = true;
        }

        if (hasMoved)
        {
            DeleteIfEmpty(legacyRoot);
        }

        return hasMoved;
    }

    private static bool IsDirectlyIn(string path, string parent) =>
        string.Equals(
            Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(path)),
            Path.TrimEndingDirectorySeparator(parent),
            StringComparison.OrdinalIgnoreCase);

    /// <summary>Removes the old parent folder once nothing is left in it; anything still inside keeps it.</summary>
    private static void DeleteIfEmpty(string folder)
    {
        try
        {
            if (Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any())
            {
                Directory.Delete(folder, recursive: false);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            ErrorLog.Write($"Removing the empty folder '{folder}'", exception);
        }
    }
}
