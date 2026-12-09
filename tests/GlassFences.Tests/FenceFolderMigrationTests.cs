using GlassFences.Models;
using GlassFences.Services;

namespace GlassFences.Tests;

public sealed class FenceFolderMigrationTests : IDisposable
{
    private const string LegacyRoot = @"C:\Users\Moi\GlassFences";
    private const string Desktop = @"C:\Users\Moi\Desktop";

    private readonly string _temporaryRoot = Path.Combine(Path.GetTempPath(), "GlassFencesTests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void Plan_OnlyMovesExistingFoldersDirectlyInTheLegacyRoot()
    {
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            $@"{LegacyRoot}\games", $@"{LegacyRoot}\games\saves", @"D:\Projets",
        };
        string[] folders = [$@"{LegacyRoot}\games", $@"{LegacyRoot}\games\saves", @"D:\Projets", $@"{LegacyRoot}\missing"];

        var plan = FenceFolderMigration.Plan(folders, LegacyRoot, Desktop, existing.Contains);

        Assert.Equal(new[] { ($@"{LegacyRoot}\games", $@"{Desktop}\games") }, plan);
    }

    [Fact]
    public void Plan_NameTakenOnTheDesktop_GetsANumberedName()
    {
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            $@"{LegacyRoot}\games", $@"{LegacyRoot}\other", $@"{Desktop}\games",
        };

        var plan = FenceFolderMigration.Plan([$@"{LegacyRoot}\games", $@"{LegacyRoot}\other"], LegacyRoot, Desktop, existing.Contains);

        Assert.Equal($@"{Desktop}\games (2)", plan[0].Target);
        Assert.Equal($@"{Desktop}\other", plan[1].Target);
    }

    [Fact]
    public void Plan_FolderSharedByTwoFences_IsMovedOnce()
    {
        var plan = FenceFolderMigration.Plan(
            [$@"{LegacyRoot}\games", $@"{LegacyRoot}\GAMES"], LegacyRoot, Desktop, path => path.StartsWith(LegacyRoot));

        Assert.Single(plan);
    }

    [Fact]
    public void Run_MovesTheFolderWithItsFilesAndRemovesTheEmptyLegacyRoot()
    {
        string legacyRoot = Directory.CreateDirectory(Path.Combine(_temporaryRoot, "GlassFences")).FullName;
        string desktop = Directory.CreateDirectory(Path.Combine(_temporaryRoot, "Desktop")).FullName;
        string games = Directory.CreateDirectory(Path.Combine(legacyRoot, "games")).FullName;
        File.WriteAllText(Path.Combine(games, "save.txt"), "level 3");
        var config = new AppConfig();
        config.Fences.Add(new FenceConfig { Title = "games", FolderPath = games });

        bool hasChanged = FenceFolderMigration.Run(config, legacyRoot, desktop);

        Assert.True(hasChanged);
        Assert.Equal(Path.Combine(desktop, "games"), config.Fences[0].FolderPath);
        Assert.Equal("level 3", File.ReadAllText(Path.Combine(desktop, "games", "save.txt")));
        Assert.False(Directory.Exists(legacyRoot));
    }

    [Fact]
    public void Run_FolderChosenByTheUser_MovesNothing()
    {
        string legacyRoot = Directory.CreateDirectory(Path.Combine(_temporaryRoot, "GlassFences")).FullName;
        string games = Directory.CreateDirectory(Path.Combine(legacyRoot, "games")).FullName;
        var config = new AppConfig { Settings = { FencesRootFolder = legacyRoot } };
        config.Fences.Add(new FenceConfig { Title = "games", FolderPath = games });

        Assert.False(FenceFolderMigration.Run(config, legacyRoot, Path.Combine(_temporaryRoot, "Desktop")));
        Assert.True(Directory.Exists(games));
    }

    public void Dispose()
    {
        if (Directory.Exists(_temporaryRoot))
        {
            Directory.Delete(_temporaryRoot, recursive: true);
        }
    }
}
