using GlassFences.Services;

namespace GlassFences.Tests;

public sealed class FenceNamingTests
{
    [Fact]
    public void GetUniqueTitle_UsesTheDefaultTitleFirst()
    {
        Assert.Equal("Nouvelle fence", FenceNaming.GetUniqueTitle(new[] { "Projets" }));
    }

    [Fact]
    public void GetUniqueTitle_AppendsTheFirstFreeNumber()
    {
        Assert.Equal("Nouvelle fence 3", FenceNaming.GetUniqueTitle(new[] { "Nouvelle fence", "nouvelle fence 2" }));
    }

    [Theory]
    [InlineData("Projets", "Projets")]
    [InlineData("Clients: 2026 / Q1", "Clients_ 2026 _ Q1")]
    [InlineData("  Fin.  ", "Fin")]
    [InlineData("CON", "Fence")]
    [InlineData("???", "___")]
    public void ToFolderName_ProducesValidNames(string title, string expected)
    {
        Assert.Equal(expected, FenceNaming.ToFolderName(title));
    }

    [Fact]
    public void GetAvailablePath_SkipsExistingFolders()
    {
        var existing = new HashSet<string> { @"C:\Fences\Projets", @"C:\Fences\Projets (2)" };

        Assert.Equal(@"C:\Fences\Projets (3)", FenceNaming.GetAvailablePath(@"C:\Fences", "Projets", existing.Contains));
    }
}
