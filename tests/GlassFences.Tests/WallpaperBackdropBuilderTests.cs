using System.Windows.Media;
using System.Windows.Media.Imaging;
using GlassFences.Glass;
using GlassFences.Models;

namespace GlassFences.Tests;

public sealed class WallpaperBackdropBuilderTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "GlassFences.Tests", Guid.NewGuid().ToString("N"));

    public WallpaperBackdropBuilderTests() => Directory.CreateDirectory(_directory);

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public void Build_SolidColour_FillsTheBackdrop()
    {
        var monitor = new PixelRect(0, 0, 800, 600);
        var info = new WallpaperInfo([new MonitorWallpaper(monitor, null)], WallpaperFit.Fill, Color.FromRgb(128, 128, 128));

        var backdrop = WallpaperBackdropBuilder.Build(info, monitor, 1.0);

        Assert.Equal(200, backdrop.Image.PixelWidth);
        Assert.Equal(150, backdrop.Image.PixelHeight);
        Assert.Equal(Color.FromRgb(128, 128, 128), backdrop.GetAverageColor(monitor));
    }

    [Fact]
    public void Build_TwoMonitors_DrawsEachWallpaperAtItsPlace()
    {
        string redImage = CreateImage("red.png", Colors.Red);
        string blueImage = CreateImage("blue.png", Colors.Blue);
        var left = new PixelRect(-1920, 0, 1920, 1080);
        var right = new PixelRect(0, 0, 1920, 1080);
        var info = new WallpaperInfo([new MonitorWallpaper(right, blueImage), new MonitorWallpaper(left, redImage)], WallpaperFit.Fill, Colors.Black);

        var backdrop = WallpaperBackdropBuilder.Build(info, left.Union(right), 1.0);

        // Far from the seam the blur has no effect; saturation keeps pure colours pure.
        var leftColor = backdrop.GetAverageColor(new PixelRect(-1600, 300, 400, 400))!.Value;
        var rightColor = backdrop.GetAverageColor(new PixelRect(1200, 300, 400, 400))!.Value;
        Assert.True(leftColor.R > 240 && leftColor.B < 15);
        Assert.True(rightColor.B > 240 && rightColor.R < 15);
    }

    [Fact]
    public void Build_UnreadableImage_KeepsTheBackgroundColour()
    {
        string brokenImage = Path.Combine(_directory, "broken.jpg");
        File.WriteAllText(brokenImage, "not an image");
        var monitor = new PixelRect(0, 0, 400, 400);
        var info = new WallpaperInfo([new MonitorWallpaper(monitor, brokenImage)], WallpaperFit.Fill, Color.FromRgb(90, 90, 90));

        var backdrop = WallpaperBackdropBuilder.Build(info, monitor, 1.0);

        Assert.Equal(Color.FromRgb(90, 90, 90), backdrop.GetAverageColor(monitor));
    }

    [Fact]
    public void GetViewbox_MapsScreenPixelsToBackdropPixels()
    {
        var monitor = new PixelRect(-800, 0, 1600, 800);
        var info = new WallpaperInfo([new MonitorWallpaper(monitor, null)], WallpaperFit.Fill, Colors.Black);
        var backdrop = WallpaperBackdropBuilder.Build(info, monitor, 1.0);

        var viewbox = backdrop.GetViewbox(new PixelRect(-400, 200, 400, 120));

        Assert.Equal(new System.Windows.Rect(100, 50, 100, 30), viewbox);
    }

    private string CreateImage(string fileName, Color color)
    {
        var pixels = new BgraImage(64, 36);
        ImageFilters.Fill(pixels, new PixelRect(0, 0, 64, 36), color);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(pixels.ToBitmapSource()));
        string path = Path.Combine(_directory, fileName);
        using var stream = File.Create(path);
        encoder.Save(stream);
        return path;
    }
}
