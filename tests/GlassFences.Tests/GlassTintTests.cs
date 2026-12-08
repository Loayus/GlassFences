using System.Windows.Media;
using GlassFences.Glass;
using GlassFences.Models;

namespace GlassFences.Tests;

public sealed class GlassTintTests
{
    private static readonly Color Accent = Color.FromRgb(0x00, 0x78, 0xD4);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Resolve_WithoutValue_IsNeutral(string? value)
    {
        Assert.Null(GlassTint.Resolve(value, Accent));
    }

    [Theory]
    [InlineData("accent")]
    [InlineData(" Accent ")]
    public void Resolve_Accent_FollowsTheWindowsAccent(string value)
    {
        Assert.Equal(Accent, GlassTint.Resolve(value, Accent));
    }

    [Fact]
    public void Resolve_ReadsAHexColour()
    {
        Assert.Equal(Color.FromRgb(0xBF, 0x5A, 0xF2), GlassTint.Resolve("#bf5af2", Accent));
    }

    [Theory]
    [InlineData("bleu")]
    [InlineData("#12345")]
    [InlineData("#GGGGGG")]
    [InlineData("123456")]
    public void Resolve_IgnoresUnreadableValues(string value)
    {
        Assert.Null(GlassTint.Resolve(value, Accent));
    }

    [Fact]
    public void Format_RoundTrips()
    {
        var color = Color.FromRgb(0x0A, 0x84, 0xFF);

        Assert.Equal("#0A84FF", GlassTint.Format(color));
        Assert.Equal(color, GlassTint.Resolve(GlassTint.Format(color), Accent));
    }

    [Theory]
    [InlineData(AppearanceMode.System, true, true)]
    [InlineData(AppearanceMode.System, false, false)]
    [InlineData(AppearanceMode.Light, false, true)]
    [InlineData(AppearanceMode.Dark, true, false)]
    public void ApplyAppearance_ForcesTheChosenTheme(AppearanceMode appearance, bool isWindowsLight, bool isExpectedLight)
    {
        var windowsTheme = GlassTheme.Default with { IsLight = isWindowsLight };

        var theme = GlassEnvironment.ApplyAppearance(windowsTheme, appearance);

        Assert.Equal(isExpectedLight, theme.IsLight);
        Assert.Equal(windowsTheme.IsTransparencyEnabled, theme.IsTransparencyEnabled);
    }
}
