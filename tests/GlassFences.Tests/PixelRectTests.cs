using GlassFences.Models;

namespace GlassFences.Tests;

public sealed class PixelRectTests
{
    [Fact]
    public void FromEdges_ComputesSize()
    {
        var rect = PixelRect.FromEdges(10, 20, 110, 70);

        Assert.Equal(new PixelRect(10, 20, 100, 50), rect);
        Assert.Equal(110, rect.Right);
        Assert.Equal(70, rect.Bottom);
    }

    [Fact]
    public void Inflate_GrowsOnEverySide()
    {
        Assert.Equal(new PixelRect(5, 15, 110, 60), new PixelRect(10, 20, 100, 50).Inflate(5, 5));
    }

    [Theory]
    [InlineData(0, 0, 100, 100, 50, 50, 100, 100, 2500)]
    [InlineData(0, 0, 100, 100, 100, 0, 50, 50, 0)]
    [InlineData(0, 0, 100, 100, 10, 10, 20, 20, 400)]
    public void IntersectionArea_IsComputed(int x1, int y1, int w1, int h1, int x2, int y2, int w2, int h2, long expected)
    {
        Assert.Equal(expected, new PixelRect(x1, y1, w1, h1).IntersectionArea(new PixelRect(x2, y2, w2, h2)));
    }

    [Fact]
    public void ClampInto_MovesRectInsideBounds()
    {
        var bounds = new PixelRect(0, 0, 1920, 1080);

        Assert.Equal(new PixelRect(1620, 0, 300, 200), new PixelRect(1800, -50, 300, 200).ClampInto(bounds));
    }

    [Fact]
    public void ClampInto_ShrinksRectLargerThanBounds()
    {
        var bounds = new PixelRect(0, 0, 800, 600);

        Assert.Equal(new PixelRect(0, 0, 800, 600), new PixelRect(-10, -10, 1000, 900).ClampInto(bounds));
    }
}
