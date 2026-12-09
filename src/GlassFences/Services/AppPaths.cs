namespace GlassFences.Services;

/// <summary>Well-known file system locations used by the application.</summary>
internal sealed class AppPaths
{
    public AppPaths(string? configDirectoryOverride)
    {
        ConfigDirectory = string.IsNullOrWhiteSpace(configDirectoryOverride)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GlassFences")
            : Path.GetFullPath(configDirectoryOverride);
        IsCustomConfigDirectory = !string.IsNullOrWhiteSpace(configDirectoryOverride);
    }

    /// <summary>Directory holding <c>config.json</c>, normally <c>%AppData%\GlassFences</c>.</summary>
    public string ConfigDirectory { get; }

    /// <summary>True when the configuration directory was overridden from the command line.</summary>
    public bool IsCustomConfigDirectory { get; }

    public string ConfigFilePath => Path.Combine(ConfigDirectory, "config.json");

    /// <summary>
    /// Default parent folder of the folders created for new fences: the desktop, so that each fence also shows there
    /// as a folder holding its files.
    /// </summary>
    public static string DefaultFencesRoot => Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

    /// <summary>Where earlier versions created the folders of new fences; see <see cref="FenceFolderMigration" />.</summary>
    public static string LegacyFencesRoot =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "GlassFences");
}
