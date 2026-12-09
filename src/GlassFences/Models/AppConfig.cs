namespace GlassFences.Models;

/// <summary>Root of the persisted configuration (<c>%AppData%\GlassFences\config.json</c>).</summary>
public sealed class AppConfig
{
    /// <summary>Bumped whenever the file format changes in a non backward-compatible way.</summary>
    public int SchemaVersion { get; set; } = 1;

    public AppSettings Settings { get; set; } = new();

    public List<FenceConfig> Fences { get; set; } = new();

    /// <summary>Fence positions, one layout per screen configuration (see <see cref="ScreenLayout"/>).</summary>
    public Dictionary<string, ScreenLayout> Layouts { get; set; } = new();

    /// <summary>Key of the screen configuration that was active when the layout was last saved.</summary>
    public string? LastLayoutKey { get; set; }
}
