using System.Windows.Media;
using GlassFences.Glass;

namespace GlassFences.Tests;

public class GlassPaletteTests
{
    private static readonly GlassTheme LightTheme = new(true, true, false, Colors.White, Colors.Black);
    private static readonly GlassTheme DarkTheme = new(false, true, false, Colors.White, Colors.Black);

    [Fact]
    public void Compute_DarkWallpaper_UsesLightText()
    {
        var colors = GlassPalette.Compute(DarkTheme, Color.FromRgb(20, 30, 60));

        Assert.Equal(GlassPalette.LightText, colors.Foreground);
        Assert.True(colors.IsBackdropVisible);
        Assert.Equal(Math.Round(GlassPalette.DefaultDarkOpacity * 255), colors.Fill.A);
    }

    [Fact]
    public void Compute_BrightWallpaper_UsesDarkText()
    {
        var colors = GlassPalette.Compute(LightTheme, Color.FromRgb(235, 230, 220));

        Assert.Equal(GlassPalette.DarkText, colors.Foreground);
    }

    [Theory]
    [InlineData(true, 118, 118, 118)]
    [InlineData(false, 173, 173, 173)]
    [InlineData(true, 87, 87, 87)]
    [InlineData(true, 200, 60, 60)]
    [InlineData(false, 90, 160, 90)]
    public void Compute_AnyWallpaper_ReachesReadableContrast(bool isLight, byte red, byte green, byte blue)
    {
        var backdrop = Color.FromRgb(red, green, blue);

        var colors = GlassPalette.Compute(isLight ? LightTheme : DarkTheme, backdrop);

        var surface = ContrastHelper.Blend(Color.FromRgb(colors.Fill.R, colors.Fill.G, colors.Fill.B), colors.Fill.A / 255.0, backdrop);
        Assert.True(ContrastHelper.GetContrastRatio(colors.Foreground, surface) >= ContrastHelper.MinimumTextContrast);
    }

    [Fact]
    public void Compute_MidGreyWallpaper_RaisesTintOpacity()
    {
        // White tint at the default opacity over this grey gives a surface where no text colour reaches 4.5:1.
        var colors = GlassPalette.Compute(LightTheme, Color.FromRgb(87, 87, 87));

        Assert.True(colors.Fill.A > Math.Round(GlassPalette.DefaultLightOpacity * 255));
        Assert.True(colors.Fill.A <= Math.Round(GlassPalette.MaximumAutomaticOpacity * 255));
    }

    [Fact]
    public void Compute_TransparencyDisabled_IsOpaque()
    {
        var colors = GlassPalette.Compute(LightTheme with { IsTransparencyEnabled = false }, Color.FromRgb(20, 20, 20));

        Assert.False(colors.IsBackdropVisible);
        Assert.Equal(255, colors.Fill.A);
        Assert.Equal(GlassPalette.DarkText, colors.Foreground);
    }

    [Fact]
    public void Compute_UnknownWallpaper_IsOpaque()
    {
        var colors = GlassPalette.Compute(DarkTheme, averageBackdrop: null);

        Assert.False(colors.IsBackdropVisible);
        Assert.Equal(255, colors.Fill.A);
        Assert.Equal(GlassPalette.LightText, colors.Foreground);
    }

    [Fact]
    public void Compute_HighContrast_UsesSystemColors()
    {
        var theme = new GlassTheme(false, true, true, Colors.Black, Colors.Yellow);

        var colors = GlassPalette.Compute(theme, Color.FromRgb(200, 200, 200));

        Assert.Equal(Colors.Black, colors.Fill);
        Assert.Equal(Colors.Yellow, colors.Foreground);
        Assert.False(colors.IsBackdropVisible);
    }

    [Fact]
    public void Compute_CustomTintAndOpacity_AreApplied()
    {
        var tint = Color.FromRgb(30, 90, 200);

        var colors = GlassPalette.Compute(DarkTheme, Color.FromRgb(10, 10, 10), tint, 0.5);

        var darkGlass = Color.FromRgb(0x1C, 0x1C, 0x22);
        var expected = ContrastHelper.Blend(tint, GlassPalette.CustomTintStrength, darkGlass);
        Assert.Equal(Color.FromArgb(128, expected.R, expected.G, expected.B), colors.Fill);
    }

    [Fact]
    public void Compute_CustomTint_KeepsTheLightOrDarkGlass()
    {
        var tint = Color.FromRgb(191, 90, 242);
        var wallpaper = Color.FromRgb(128, 128, 128);

        var light = GlassPalette.Compute(LightTheme, wallpaper, tint, 0.5);
        var dark = GlassPalette.Compute(DarkTheme, wallpaper, tint, 0.5);

        Assert.True(ContrastHelper.GetRelativeLuminance(light.Fill) > ContrastHelper.GetRelativeLuminance(dark.Fill));
        Assert.True(light.Fill.B > light.Fill.G && dark.Fill.B > dark.Fill.G, "The hue of the tint is kept");
    }
}
