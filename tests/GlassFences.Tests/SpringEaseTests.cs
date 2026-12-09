using GlassFences.Glass;

namespace GlassFences.Tests;

public class SpringEaseTests
{
    [Theory]
    [InlineData(0.62)]
    [InlineData(1.0)]
    public void Evaluate_StartsAtZeroAndEndsOnTarget(double dampingRatio)
    {
        var ease = new SpringEase { DampingRatio = dampingRatio };

        Assert.Equal(0, ease.Evaluate(0), 9);
        Assert.Equal(1, ease.Evaluate(1), 9);
    }

    [Fact]
    public void Evaluate_Underdamped_OvershootsSlightly()
    {
        var ease = new SpringEase { DampingRatio = 0.62 };

        double peak = Enumerable.Range(0, 101).Max(step => ease.Evaluate(step / 100.0));

        Assert.InRange(peak, 1.02, 1.15);
    }

    [Fact]
    public void Evaluate_CriticallyDamped_RisesWithoutOvershoot()
    {
        var ease = new SpringEase { DampingRatio = 1 };
        var values = Enumerable.Range(0, 101).Select(step => ease.Evaluate(step / 100.0)).ToList();

        Assert.All(values, value => Assert.InRange(value, 0, 1));
        Assert.All(values.Zip(values.Skip(1)), pair => Assert.True(pair.Second >= pair.First));
    }

    [Fact]
    public void Ease_UsesTheSpringCurveAsIs()
    {
        var ease = new SpringEase();

        Assert.Equal(ease.Evaluate(0.3), ease.Ease(0.3), 9);
    }
}
