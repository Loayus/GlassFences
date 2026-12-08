using System.Windows;
using GlassFences.Services;

namespace GlassFences.Tests;

public sealed class DropEffectResolverTests
{
    private const DragDropEffects AllEffects = DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link;

    [Fact]
    public void Resolve_MovesWithinTheSameVolume()
    {
        var effect = DropEffectResolver.Resolve(new[] { @"C:\Users\me\Desktop\a.txt" }, @"C:\Fences\Projets", false, false, AllEffects);

        Assert.Equal(DragDropEffects.Move, effect);
    }

    [Fact]
    public void Resolve_CopiesAcrossVolumes()
    {
        var effect = DropEffectResolver.Resolve(new[] { @"D:\Photos\a.jpg" }, @"C:\Fences\Projets", false, false, AllEffects);

        Assert.Equal(DragDropEffects.Copy, effect);
    }

    [Theory]
    [InlineData(true, false, DragDropEffects.Copy)]
    [InlineData(false, true, DragDropEffects.Move)]
    public void Resolve_HonoursModifierKeys(bool isControlDown, bool isShiftDown, DragDropEffects expected)
    {
        var effect = DropEffectResolver.Resolve(new[] { @"D:\Photos\a.jpg" }, @"C:\Fences\Projets", isControlDown, isShiftDown, AllEffects);

        Assert.Equal(expected, effect);
    }

    [Fact]
    public void Resolve_RefusesFilesAlreadyInTheDestination()
    {
        var effect = DropEffectResolver.Resolve(new[] { @"C:\Fences\Projets\a.txt" }, @"C:\Fences\Projets\", false, false, AllEffects);

        Assert.Equal(DragDropEffects.None, effect);
    }

    [Fact]
    public void Resolve_RefusesDroppingAFolderIntoItself()
    {
        var effect = DropEffectResolver.Resolve(new[] { @"C:\Fences\Projets" }, @"C:\Fences\Projets\Sous-dossier", false, false, AllEffects);

        Assert.Equal(DragDropEffects.None, effect);
    }

    [Fact]
    public void Resolve_FallsBackToAnAllowedEffect()
    {
        var effect = DropEffectResolver.Resolve(new[] { @"C:\Users\me\a.txt" }, @"C:\Fences\Projets", false, false, DragDropEffects.Copy);

        Assert.Equal(DragDropEffects.Copy, effect);
    }

    [Fact]
    public void ToDoubleNullTerminated_SeparatesPathsWithNulls()
    {
        Assert.Equal("C:\\a\0C:\\b\0", ShellFileOperations.ToDoubleNullTerminated(new[] { @"C:\a", @"C:\b" }));
    }
}
