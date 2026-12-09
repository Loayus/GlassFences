using GlassFences.Services;

namespace GlassFences.Tests;

public sealed class DisplayNameFormatterTests
{
    [Theory]
    [InlineData("Rapport.pdf", false, true, "Rapport")]
    [InlineData("Rapport.pdf", false, false, "Rapport.pdf")]
    [InlineData("Navigateur.lnk", false, false, "Navigateur")]
    [InlineData("Site.url", false, false, "Site")]
    [InlineData(".gitignore", false, true, ".gitignore")]
    [InlineData("Makefile", false, true, "Makefile")]
    [InlineData("Projets.2026", true, true, "Projets.2026")]
    public void Format_MimicsExplorer(string fileName, bool isDirectory, bool isExtensionHidden, string expected)
    {
        Assert.Equal(expected, DisplayNameFormatter.Format(fileName, isDirectory, isExtensionHidden));
    }
}
