using GlassFences.Models;
using GlassFences.Services;

namespace GlassFences.Tests;

public sealed class SnapEngineTests
{
    private static readonly SnapOptions Options = new(Threshold: 12, GridSize: 10, Gap: 10);
    private static readonly PixelRect[] WorkAreas = { new(0, 0, 1920, 1040) };
    private static readonly PixelRect[] NoOthers = Array.Empty<PixelRect>();

    [Fact]
    public void SnapMove_AttractsToScreenEdgeWithGap()
    {
        var snapped = SnapEngine.SnapMove(new PixelRect(16, 503, 300, 200), NoOthers, WorkAreas, Options);

        Assert.Equal(10, snapped.X);
    }

    [Fact]
    public void SnapMove_FallsBackToGridWhenNothingIsClose()
    {
        var snapped = SnapEngine.SnapMove(new PixelRect(503, 487, 300, 200), NoOthers, WorkAreas, Options);

        Assert.Equal(new PixelRect(500, 490, 300, 200), snapped);
    }

    [Fact]
    public void SnapMove_PlacesFenceNextToNeighbourWithGap()
    {
        var neighbour = new PixelRect(100, 100, 300, 200);

        var snapped = SnapEngine.SnapMove(new PixelRect(415, 120, 300, 200), new[] { neighbour }, WorkAreas, Options);

        Assert.Equal(neighbour.Right + Options.Gap, snapped.X);
    }

    [Fact]
    public void SnapMove_AlignsTopEdgesWithNeighbour()
    {
        var neighbour = new PixelRect(100, 103, 300, 200);

        var snapped = SnapEngine.SnapMove(new PixelRect(700, 108, 300, 200), new[] { neighbour }, WorkAreas, Options);

        Assert.Equal(103, snapped.Y);
    }

    [Fact]
    public void SnapMove_DoesNotSnapSideBySideToFenceFarAway()
    {
        var neighbour = new PixelRect(100, 800, 300, 100);

        var snapped = SnapEngine.SnapMove(new PixelRect(415, 100, 300, 200), new[] { neighbour }, WorkAreas, Options);

        Assert.NotEqual(neighbour.Right + Options.Gap, snapped.X);
    }

    [Fact]
    public void SnapMove_NeverChangesSize()
    {
        var proposed = new PixelRect(333, 444, 321, 123);

        var snapped = SnapEngine.SnapMove(proposed, new[] { new PixelRect(0, 0, 100, 100) }, WorkAreas, Options);

        Assert.Equal(proposed.Width, snapped.Width);
        Assert.Equal(proposed.Height, snapped.Height);
    }

    [Fact]
    public void SnapResize_OnlyMovesDraggedEdge()
    {
        var snapped = SnapEngine.SnapResize(new PixelRect(203, 207, 296, 200), ResizeEdges.Right, NoOthers, WorkAreas, Options, 100, 60);

        Assert.Equal(203, snapped.X);
        Assert.Equal(207, snapped.Y);
        Assert.Equal(500, snapped.Right);
    }

    [Fact]
    public void SnapResize_EnforcesMinimumSizeFromTheDraggedEdge()
    {
        var snapped = SnapEngine.SnapResize(new PixelRect(500, 300, 20, 10), ResizeEdges.Left | ResizeEdges.Top, NoOthers, WorkAreas, Options, 160, 90);

        Assert.Equal(520, snapped.Right);
        Assert.Equal(310, snapped.Bottom);
        Assert.Equal(160, snapped.Width);
        Assert.Equal(90, snapped.Height);
    }
}
