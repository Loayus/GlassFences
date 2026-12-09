using GlassFences.Models;
using GlassFences.Services;

namespace GlassFences.Tests;

public class LayoutMapperTests
{
    private static readonly Guid FenceId = Guid.NewGuid();

    private static readonly MonitorDescriptor Laptop = Monitor(0, 0, 1920, 1080, 1.0);
    private static readonly MonitorDescriptor RightScreen = Monitor(1920, 0, 2560, 1440, 1.0);

    [Fact]
    public void Map_SameMonitors_KeepsTheFence()
    {
        var bounds = new PixelRect(100, 100, 300, 200);

        var mapped = LayoutMapper.Map(Single(bounds), [Laptop, RightScreen], [Laptop, RightScreen]);

        Assert.Equal(bounds, mapped[FenceId]);
    }

    [Fact]
    public void Map_UnpluggedScreen_MovesTheFenceToTheRemainingOne()
    {
        var onRightScreen = new PixelRect(3000, 600, 400, 300);

        var mapped = LayoutMapper.Map(Single(onRightScreen), [Laptop, RightScreen], [Laptop])[FenceId];

        Assert.Equal(new PixelRect(0, 0, 1920, 1080).Intersect(mapped), mapped);
        Assert.Equal(400, mapped.Width);
    }

    [Fact]
    public void Map_ResolutionChange_KeepsTheRelativePlace()
    {
        var bounds = new PixelRect(1500, 800, 200, 100);
        var smaller = Monitor(0, 0, 1280, 720, 1.0);

        var mapped = LayoutMapper.Map(Single(bounds), [Laptop], [smaller])[FenceId];

        // The centre (1600, 850) sits at 83 % and 79 % of the screen, so on 1280 x 720 it lands at (1067, 567).
        Assert.Equal(new PixelRect(1067 - 100, 567 - 50, 200, 100), mapped);
    }

    [Fact]
    public void Map_DpiChange_KeepsTheSizeInDips()
    {
        var bounds = new PixelRect(100, 100, 300, 200);
        var scaled = Laptop with { DpiScale = 1.5 };

        var mapped = LayoutMapper.Map(Single(bounds), [Laptop], [scaled])[FenceId];

        Assert.Equal(450, mapped.Width);
        Assert.Equal(300, mapped.Height);
    }

    [Fact]
    public void Map_RearrangedScreens_FollowsTheSameSide()
    {
        var onRightScreen = new PixelRect(2000, 100, 300, 200);
        var movedLeft = Monitor(-2560, 0, 2560, 1440, 1.0);
        var newRight = Monitor(1920, 200, 1920, 1080, 1.0);

        var mapped = LayoutMapper.Map(Single(onRightScreen), [Laptop, RightScreen], [movedLeft, Laptop, newRight])[FenceId];

        Assert.True(newRight.Bounds.Contains(mapped.CenterX, mapped.CenterY));
    }

    [Fact]
    public void EnsureVisible_OffScreenFence_IsBroughtBack()
    {
        var lost = new PixelRect(5000, 5000, 300, 200);

        var visible = LayoutMapper.EnsureVisible(lost, [Laptop]);

        Assert.Equal(new PixelRect(1620, 840, 300, 200), visible);
    }

    [Fact]
    public void EnsureVisible_MostlyVisibleFence_IsLeftAlone()
    {
        var bounds = new PixelRect(1800, 100, 300, 200);

        Assert.Equal(bounds, LayoutMapper.EnsureVisible(bounds, [Laptop]));
    }

    [Fact]
    public void SelectSource_NoLayoutYet_ReturnsNull()
    {
        var source = LayoutMapper.SelectSource(new Dictionary<string, ScreenLayout>(), preferredKey: null);

        Assert.Null(source);
    }

    [Fact]
    public void SelectSource_KnownPreferredKey_ReturnsThatLayout()
    {
        var preferred = new ScreenLayout();
        var layouts = new Dictionary<string, ScreenLayout>
        {
            ["1920x1080@0,0*1"] = new() { FenceBounds = Single(new PixelRect(0, 0, 300, 200)) },
            ["2560x1440@0,0*1"] = preferred,
        };

        var source = LayoutMapper.SelectSource(layouts, "2560x1440@0,0*1");

        Assert.Equal("2560x1440@0,0*1", source?.Key);
        Assert.Same(preferred, source?.Value);
    }

    [Fact]
    public void SelectSource_UnknownPreferredKey_ReturnsTheLayoutWithTheMostFences()
    {
        var layouts = new Dictionary<string, ScreenLayout>
        {
            ["1920x1080@0,0*1"] = new(),
            ["2560x1440@0,0*1"] = new() { FenceBounds = Single(new PixelRect(0, 0, 300, 200)) },
        };

        var source = LayoutMapper.SelectSource(layouts, "1280x720@0,0*1");

        Assert.Equal("2560x1440@0,0*1", source?.Key);
    }

    private static Dictionary<Guid, PixelRect> Single(PixelRect bounds) => new() { [FenceId] = bounds };

    private static MonitorDescriptor Monitor(int x, int y, int width, int height, double dpiScale)
    {
        var bounds = new PixelRect(x, y, width, height);
        return new MonitorDescriptor(bounds, bounds with { Height = height - 40 }, dpiScale, x == 0 && y == 0);
    }
}
