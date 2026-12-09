using GlassFences.Services;

namespace GlassFences.Tests;

public sealed class FileNameValidatorTests
{
    [Theory]
    [InlineData("Rapport final.pdf")]
    [InlineData("Projets 2026")]
    [InlineData(".gitignore")]
    public void Validate_AcceptsValidNames(string name)
    {
        Assert.Null(FileNameValidator.Validate(name));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a/b")]
    [InlineData("quoi?")]
    [InlineData("fin.")]
    [InlineData("CON")]
    [InlineData("com1.txt")]
    public void Validate_RejectsInvalidNames(string name)
    {
        Assert.NotNull(FileNameValidator.Validate(name));
    }
}
