using GlassFences.Services;

namespace GlassFences.Tests;

public sealed class ShellFileOperationsTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "GlassFencesTests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task TransferAsync_MovesFilesIntoTheDestination()
    {
        string source = Path.Combine(_root, "source");
        string destination = Path.Combine(_root, "destination");
        Directory.CreateDirectory(source);
        Directory.CreateDirectory(destination);
        File.WriteAllText(Path.Combine(source, "note.txt"), "contenu");

        await ShellFileOperations.TransferAsync(new[] { Path.Combine(source, "note.txt") }, destination, isMove: true, 0);

        Assert.False(File.Exists(Path.Combine(source, "note.txt")));
        Assert.Equal("contenu", File.ReadAllText(Path.Combine(destination, "note.txt")));
    }

    [Fact]
    public async Task RenameAsync_RenamesInPlace()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Path.Combine(_root, "avant.txt"), "x");

        await ShellFileOperations.RenameAsync(Path.Combine(_root, "avant.txt"), "après.txt", 0);

        Assert.True(File.Exists(Path.Combine(_root, "après.txt")));
        Assert.False(File.Exists(Path.Combine(_root, "avant.txt")));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}
