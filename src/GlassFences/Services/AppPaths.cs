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

    /// <summary>Default parent folder of the folders created for new fences.</summary>
    public static string DefaultFencesRoot =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "GlassFences");
}
