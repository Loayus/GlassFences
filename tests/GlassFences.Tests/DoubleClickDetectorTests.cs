using GlassFences.Services;

namespace GlassFences.Tests;

public class DoubleClickDetectorTests
{
    private readonly DoubleClickDetector _detector = new(maximumInterval: 500, rectangleWidth: 4, rectangleHeight: 4);

    [Fact]
    public void RegisterPress_TwoQuickPressesAtTheSamePlace_IsADoubleClick()
    {
        Assert.False(_detector.RegisterPress(100, 100, 1000));
        Assert.True(_detector.RegisterPress(101, 99, 1300));
    }

    [Fact]
    public void RegisterPress_SlowSecondPress_IsNotADoubleClick()
    {
        _detector.RegisterPress(100, 100, 1000);

        Assert.False(_detector.RegisterPress(100, 100, 1501));
    }

    [Fact]
    public void RegisterPress_DistantSecondPress_IsNotADoubleClick()
    {
        _detector.RegisterPress(100, 100, 1000);

        Assert.False(_detector.RegisterPress(103, 100, 1100));
    }

    [Fact]
    public void RegisterPress_TripleClick_IsReportedOnce()
    {
        _detector.RegisterPress(100, 100, 1000);

        Assert.True(_detector.RegisterPress(100, 100, 1100));
        Assert.False(_detector.RegisterPress(100, 100, 1200));
        Assert.True(_detector.RegisterPress(100, 100, 1300));
    }

    [Fact]
    public void RegisterPress_HandlesTheTickCounterWrapAround()
    {
        _detector.RegisterPress(100, 100, uint.MaxValue - 100);

        Assert.True(_detector.RegisterPress(100, 100, 150));
    }

    [Fact]
    public void RegisterPress_SlowPressStartsANewSequence()
    {
        _detector.RegisterPress(100, 100, 1000);
        _detector.RegisterPress(100, 100, 2000);

        Assert.True(_detector.RegisterPress(100, 100, 2200));
    }
}
