using GlassFences.Models;
using GlassFences.Services;

namespace GlassFences.Tests;

public class FencePlacementTests
{
    private static readonly PixelRect WorkArea = new(0, 0, 1920, 1040);

    [Fact]
    public void FindBeside_CentredWindow_UsesTheRightStripWhenBothAreEqual()
    {
        var window = new PixelRect(560, 100, 800, 900);

        var bounds = FencePlacement.FindBeside(window, WorkArea, 400, 300);

        Assert.Equal(new PixelRect(1360 + 80, 100, 400, 300), bounds);
    }

    [Fact]
    public void FindBeside_WindowOnTheRight_UsesTheWiderLeftStrip()
    {
        var window = new PixelRect(1100, 50, 800, 900);

        var bounds = FencePlacement.FindBeside(window, WorkArea, 400, 300);

        Assert.Equal(new PixelRect(350, 50, 400, 300), bounds);
    }

    [Fact]
    public void FindBeside_WindowLowOnTheScreen_KeepsTheFenceInsideTheWorkArea()
    {
        var window = new PixelRect(0, 900, 800, 140);

        var bounds = FencePlacement.FindBeside(window, WorkArea, 400, 300);

        Assert.Equal(1040 - 300, bounds?.Y);
    }

    [Fact]
    public void FindBeside_NoRoomOnEitherSide_ReturnsNull()
    {
        var window = new PixelRect(300, 0, 1300, 1040);

        Assert.Null(FencePlacement.FindBeside(window, WorkArea, 400, 300));
    }
}
