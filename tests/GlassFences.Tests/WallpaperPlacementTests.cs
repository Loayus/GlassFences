using GlassFences.Glass;
using GlassFences.Models;

namespace GlassFences.Tests;

public class WallpaperPlacementTests
{
    private static readonly PixelRect Monitor = new(100, 50, 1920, 1080);

    [Fact]
    public void GetImageRect_Fill_CoversTheMonitorAndCropsTheOverflow()
    {
        // A 4:3 image on a 16:9 screen is scaled to the width and cropped at the top and bottom.
        var rect = WallpaperPlacement.GetImageRect(Monitor, 800, 600, WallpaperFit.Fill);

        Assert.Equal(new PixelRect(100, 50 + (1080 - 1440) / 2, 1920, 1440), rect);
    }

    [Fact]
    public void GetImageRect_Fit_ShowsTheWholeImage()
    {
        var rect = WallpaperPlacement.GetImageRect(Monitor, 800, 600, WallpaperFit.Fit);

        Assert.Equal(new PixelRect(100 + (1920 - 1440) / 2, 50, 1440, 1080), rect);
    }

    [Fact]
    public void GetImageRect_Stretch_IsTheMonitor()
    {
        Assert.Equal(Monitor, WallpaperPlacement.GetImageRect(Monitor, 800, 600, WallpaperFit.Stretch));
    }

    [Fact]
    public void GetImageRect_Center_KeepsTheNativeSize()
    {
        var rect = WallpaperPlacement.GetImageRect(Monitor, 800, 600, WallpaperFit.Center);

        Assert.Equal(new PixelRect(100 + 560, 50 + 240, 800, 600), rect);
    }

    [Fact]
    public void GetImageRect_Tile_StartsAtTheMonitorOrigin()
    {
        Assert.Equal(new PixelRect(100, 50, 64, 32), WallpaperPlacement.GetImageRect(Monitor, 64, 32, WallpaperFit.Tile));
    }

    [Fact]
    public void GetImageRect_Span_FillsTheGivenArea()
    {
        var everyMonitor = new PixelRect(0, 0, 3840, 1080);

        var rect = WallpaperPlacement.GetImageRect(everyMonitor, 1920, 1080, WallpaperFit.Span);

        Assert.Equal(new PixelRect(0, (1080 - 2160) / 2, 3840, 2160), rect);
    }
}
