using System.Windows.Media;
using GlassFences.Glass;

namespace GlassFences.Tests;

public class ContrastHelperTests
{
    [Fact]
    public void GetRelativeLuminance_ReturnsBoundsForBlackAndWhite()
    {
        Assert.Equal(0, ContrastHelper.GetRelativeLuminance(Colors.Black), 6);
        Assert.Equal(1, ContrastHelper.GetRelativeLuminance(Colors.White), 6);
    }

    [Fact]
    public void GetContrastRatio_BlackOnWhite_Is21()
    {
        Assert.Equal(21, ContrastHelper.GetContrastRatio(Colors.Black, Colors.White), 3);
        Assert.Equal(21, ContrastHelper.GetContrastRatio(Colors.White, Colors.Black), 3);
    }

    [Fact]
    public void GetContrastRatio_SameColor_IsOne()
    {
        var color = Color.FromRgb(120, 80, 200);

        Assert.Equal(1, ContrastHelper.GetContrastRatio(color, color), 6);
    }

    [Fact]
    public void GetContrastRatio_MatchesKnownWcagValue()
    {
        // #777777 on white is the classic example just below the AA threshold (4.48:1).
        double ratio = ContrastHelper.GetContrastRatio(Color.FromRgb(0x77, 0x77, 0x77), Colors.White);

        Assert.Equal(4.48, ratio, 2);
    }

    [Fact]
    public void Blend_MixesChannelsByOpacity()
    {
        var blended = ContrastHelper.Blend(Colors.White, 0.25, Color.FromRgb(0, 100, 200));

        Assert.Equal(Color.FromRgb(64, 139, 214), blended);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Blend_AtTheEnds_ReturnsOneOfTheInputs(double opacity)
    {
        var overlay = Color.FromRgb(10, 20, 30);
        var background = Color.FromRgb(200, 210, 220);

        var blended = ContrastHelper.Blend(overlay, opacity, background);

        Assert.Equal(opacity == 0 ? background : overlay, blended);
    }
}
