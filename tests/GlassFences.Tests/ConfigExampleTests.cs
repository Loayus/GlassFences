using GlassFences.Models;
using GlassFences.Services;

namespace GlassFences.Tests;

/// <summary>Keeps the documented example configuration readable by the application.</summary>
public sealed class ConfigExampleTests
{
    [Fact]
    public void Example_IsAValidConfiguration()
    {
        string path = Path.Combine(FindRepositoryRoot(), "docs", "config.example.json");

        var config = ConfigService.Deserialize(File.ReadAllText(path));

        Assert.NotNull(config);
        Assert.Equal(2, config.Fences.Count);
        Assert.Equal(AppearanceMode.System, config.Settings.Appearance);
        Assert.Equal("accent", config.Settings.GlassTint);
        Assert.All(config.Layouts.Values, layout => Assert.Equal(2, layout.FenceBounds.Count));
        Assert.Contains(config.LastLayoutKey!, config.Layouts.Keys);
        Assert.All(config.Layouts.Keys, key => Assert.NotEmpty(ScreenLayoutKey.Parse(key)));
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "GlassFences.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("GlassFences.sln not found above the test output.");
    }
}
