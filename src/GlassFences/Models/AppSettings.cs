namespace GlassFences.Models;

/// <summary>Global, user-editable application settings.</summary>
public sealed class AppSettings
{
    /// <summary>Folder in which new fences create their own folder. Null means the default location.</summary>
    public string? FencesRootFolder { get; set; }
}
