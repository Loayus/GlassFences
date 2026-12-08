using GlassFences.Models;
using GlassFences.Services;

namespace GlassFences.Tests;

public sealed class ConfigServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "GlassFencesTests", Guid.NewGuid().ToString("N"));

    private string ConfigPath => Path.Combine(_directory, "config.json");

    [Fact]
    public void Load_ReturnsDefaults_WhenFileIsMissing()
    {
        var config = new ConfigService(ConfigPath).Load();

        Assert.Empty(config.Fences);
        Assert.Empty(config.Layouts);
    }

    [Fact]
    public void SaveThenLoad_RoundTripsFencesAndLayouts()
    {
        var service = new ConfigService(ConfigPath);
        var fence = new FenceConfig { Title = "Projets", FolderPath = @"C:\Users\me\Desktop\Projets" };
        var config = new AppConfig { Fences = { fence }, LastLayoutKey = "1920x1080@0,0*1" };
        config.Layouts["1920x1080@0,0*1"] = new ScreenLayout { FenceBounds = { [fence.Id] = new PixelRect(10, 20, 300, 200) } };

        service.Save(config);
        var loaded = service.Load();

        var loadedFence = Assert.Single(loaded.Fences);
        Assert.Equal(fence.Id, loadedFence.Id);
        Assert.Equal("Projets", loadedFence.Title);
        Assert.Equal(new PixelRect(10, 20, 300, 200), loaded.Layouts["1920x1080@0,0*1"].FenceBounds[fence.Id]);
    }

    [Fact]
    public void SaveThenLoad_KeepsRolledUpState()
    {
        var service = new ConfigService(ConfigPath);
        var config = new AppConfig { Fences = { new FenceConfig { Title = "Jeux", IsRolledUp = true }, new FenceConfig { Title = "Docs" } } };

        service.Save(config);
        var loaded = service.Load();

        Assert.True(loaded.Fences[0].IsRolledUp);
        Assert.False(loaded.Fences[1].IsRolledUp);
    }

    [Fact]
    public void Save_KeepsPreviousVersionAsBackup()
    {
        var service = new ConfigService(ConfigPath);
        service.Save(new AppConfig { LastLayoutKey = "first" });
        service.Save(new AppConfig { LastLayoutKey = "second" });

        Assert.True(File.Exists(ConfigPath + ".bak"));
        Assert.Contains("first", File.ReadAllText(ConfigPath + ".bak"));
        Assert.Equal("second", service.Load().LastLayoutKey);
    }

    [Fact]
    public void Load_FallsBackToBackupAndPreservesCorruptFile()
    {
        var service = new ConfigService(ConfigPath);
        service.Save(new AppConfig { LastLayoutKey = "good" });
        service.Save(new AppConfig { LastLayoutKey = "newer" });
        File.WriteAllText(ConfigPath, "{ this is not json");

        var loaded = service.Load();

        Assert.Equal("good", loaded.LastLayoutKey);
        Assert.Single(Directory.GetFiles(_directory, "config.json.corrupt-*"));
    }

    [Fact]
    public void Load_ToleratesNullCollectionsInHandEditedFile()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(ConfigPath, """{ "settings": null, "fences": null, "layouts": null }""");

        var config = new ConfigService(ConfigPath).Load();

        Assert.NotNull(config.Settings);
        Assert.Empty(config.Fences);
        Assert.Empty(config.Layouts);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
