namespace GlassFences.Models;

/// <summary>Persisted description of one fence. Its position lives in <see cref="ScreenLayout"/>.</summary>
public sealed class FenceConfig
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Title { get; set; } = string.Empty;

    /// <summary>Absolute path of the real folder shown by the fence.</summary>
    public string FolderPath { get; set; } = string.Empty;
}
