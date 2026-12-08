using System.Windows;
using System.Windows.Media;
using GlassFences.Glass;
using GlassFences.Models;

namespace GlassFences.Tests;

public class ImageFiltersTests
{
    [Fact]
    public void Fill_IsClippedToTheImage()
    {
        var image = new BgraImage(4, 4);

        ImageFilters.Fill(image, new PixelRect(2, -5, 10, 7), Colors.Red);

        Assert.Equal(Colors.Red, image.GetPixel(3, 1));
        Assert.Equal(Colors.Red, image.GetPixel(2, 0));
        Assert.Equal(0, image.GetPixel(1, 1).A);
        Assert.Equal(0, image.GetPixel(3, 2).A);
    }

    [Fact]
    public void BoxBlur_UniformImage_IsUnchanged()
    {
        var image = new BgraImage(20, 10);
        var color = Color.FromRgb(30, 120, 210);
        ImageFilters.Fill(image, new PixelRect(0, 0, 20, 10), color);

        ImageFilters.BoxBlur(image, 4);

        Assert.All(Enumerable.Range(0, 20), x => Assert.Equal(color, image.GetPixel(x, 5)));
        Assert.Equal(color, image.GetPixel(0, 0));
        Assert.Equal(color, image.GetPixel(19, 9));
    }

    [Fact]
    public void BoxBlur_SpreadsABrightSpotSymmetrically()
    {
        var image = new BgraImage(21, 21);
        ImageFilters.Fill(image, new PixelRect(0, 0, 21, 21), Colors.Black);
        ImageFilters.Fill(image, new PixelRect(10, 10, 1, 1), Colors.White);

        ImageFilters.BoxBlur(image, 2);

        var center = image.GetPixel(10, 10);
        var left = image.GetPixel(7, 10);
        var right = image.GetPixel(13, 10);
        var above = image.GetPixel(10, 7);
        Assert.True(center.R < 255 && center.R > left.R);
        Assert.True(left.R > 0);
        Assert.Equal(left, right);

        // Rows and columns are rounded in a different order, hence the one level tolerance.
        Assert.InRange(left.R - above.R, -1, 1);
    }

    [Fact]
    public void Saturate_LeavesGreysUnchanged()
    {
        var image = new BgraImage(1, 1);
        var grey = Color.FromRgb(128, 128, 128);
        ImageFilters.Fill(image, new PixelRect(0, 0, 1, 1), grey);

        ImageFilters.Saturate(image, 1.7);

        Assert.Equal(grey, image.GetPixel(0, 0));
    }

    [Fact]
    public void Saturate_MakesColoursMoreVivid()
    {
        var image = new BgraImage(1, 1);
        ImageFilters.Fill(image, new PixelRect(0, 0, 1, 1), Color.FromRgb(150, 110, 100));

        ImageFilters.Saturate(image, 2);

        var result = image.GetPixel(0, 0);
        Assert.True(result.R > 150);
        Assert.True(result.B < 100);
    }

    [Fact]
    public void GetAverageColor_AveragesTheRegion()
    {
        var image = new BgraImage(4, 2);
        ImageFilters.Fill(image, new PixelRect(0, 0, 2, 2), Colors.Black);
        ImageFilters.Fill(image, new PixelRect(2, 0, 2, 2), Colors.White);

        Assert.Equal(Color.FromRgb(127, 127, 127), ImageFilters.GetAverageColor(image, new PixelRect(0, 0, 4, 2)));
        Assert.Equal(Colors.White, ImageFilters.GetAverageColor(image, new PixelRect(2, 0, 10, 10)));
        Assert.Null(ImageFilters.GetAverageColor(image, new PixelRect(10, 10, 5, 5)));
    }

    [Fact]
    public void DrawScaled_StretchesTheSourceInsideTheClip()
    {
        var source = new BgraImage(2, 1);
        ImageFilters.Fill(source, new PixelRect(0, 0, 1, 1), Colors.Red);
        ImageFilters.Fill(source, new PixelRect(1, 0, 1, 1), Colors.Blue);
        var target = new BgraImage(8, 4);

        ImageFilters.DrawScaled(target, new PixelRect(0, 0, 6, 4), source, new Rect(0, 0, 8, 4));

        Assert.Equal(Colors.Red, target.GetPixel(0, 0));
        Assert.Equal(Colors.Red, target.GetPixel(3, 3));
        Assert.Equal(Colors.Blue, target.GetPixel(4, 2));
        Assert.Equal(0, target.GetPixel(6, 0).A);
    }
}
