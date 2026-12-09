namespace GlassFences.Models;

/// <summary>Persisted description of one fence. Its position lives in <see cref="ScreenLayout"/>.</summary>
public sealed class FenceConfig
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Title { get; set; } = string.Empty;

    /// <summary>Absolute path of the real folder shown by the fence.</summary>
    public string FolderPath { get; set; } = string.Empty;

    /// <summary>Whether only the title bar is shown; the fence unrolls while the mouse is over it.</summary>
    public bool IsRolledUp { get; set; }

    /// <summary>Whether the fence stays visible when the desktop is hidden by a double click.</summary>
    public bool IsAlwaysVisible { get; set; }
}
