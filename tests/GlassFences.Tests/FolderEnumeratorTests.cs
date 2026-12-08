using GlassFences.Services;

namespace GlassFences.Tests;

public sealed class FolderEnumeratorTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "GlassFencesTests", Guid.NewGuid().ToString("N"));

    public FolderEnumeratorTests()
    {
        Directory.CreateDirectory(_folder);
    }

    [Fact]
    public void Enumerate_ListsFoldersFirstInNaturalOrder()
    {
        File.WriteAllText(Path.Combine(_folder, "file10.txt"), "x");
        File.WriteAllText(Path.Combine(_folder, "file2.txt"), "x");
        Directory.CreateDirectory(Path.Combine(_folder, "zeta"));

        var entries = FolderEnumerator.Enumerate(_folder);

        Assert.Equal(new[] { "zeta", "file2.txt", "file10.txt" }, entries.Select(entry => Path.GetFileName(entry.FullPath)));
        Assert.True(entries[0].IsDirectory);
    }

    [Fact]
    public void Enumerate_SkipsHiddenFiles()
    {
        string hidden = Path.Combine(_folder, "desktop.ini");
        File.WriteAllText(hidden, "x");
        File.SetAttributes(hidden, FileAttributes.Hidden | FileAttributes.System);
        File.WriteAllText(Path.Combine(_folder, "visible.txt"), "x");

        var entries = FolderEnumerator.Enumerate(_folder);

        Assert.Equal("visible.txt", Path.GetFileName(Assert.Single(entries).FullPath));
    }

    [Fact]
    public void Enumerate_ThrowsWhenFolderIsMissing()
    {
        Assert.Throws<DirectoryNotFoundException>(() => FolderEnumerator.Enumerate(Path.Combine(_folder, "missing")));
    }

    public void Dispose()
    {
        foreach (string file in Directory.EnumerateFiles(_folder, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(_folder, recursive: true);
    }
}
