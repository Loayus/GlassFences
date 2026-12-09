using GlassFences.Models;
using GlassFences.Services;

namespace GlassFences.Tests;

public sealed class ScreenLayoutKeyTests
{
    private static readonly MonitorDescriptor Primary =
        new(new PixelRect(0, 0, 2560, 1440), new PixelRect(0, 0, 2560, 1392), 1.5, IsPrimary: true);

    private static readonly MonitorDescriptor Secondary =
        new(new PixelRect(2560, 0, 1920, 1080), new PixelRect(2560, 0, 1920, 1040), 1.0, IsPrimary: false);

    [Fact]
    public void Compute_DescribesEachMonitor()
    {
        Assert.Equal("1920x1080@2560,0*1|2560x1440@0,0*1.5", ScreenLayoutKey.Compute(new[] { Primary, Secondary }));
    }

    [Fact]
    public void Compute_DoesNotDependOnEnumerationOrder()
    {
        Assert.Equal(
            ScreenLayoutKey.Compute(new[] { Primary, Secondary }),
            ScreenLayoutKey.Compute(new[] { Secondary, Primary }));
    }

    [Fact]
    public void Compute_ChangesWithDpi()
    {
        var rescaled = Primary with { DpiScale = 1.25 };

        Assert.NotEqual(ScreenLayoutKey.Compute(new[] { Primary }), ScreenLayoutKey.Compute(new[] { rescaled }));
    }

    [Fact]
    public void Parse_RebuildsTheMonitorsOfAKey()
    {
        var monitors = ScreenLayoutKey.Parse(ScreenLayoutKey.Compute(new[] { Primary, Secondary }));

        Assert.Equal(2, monitors.Count);
        var primary = Assert.Single(monitors, monitor => monitor.IsPrimary);
        Assert.Equal(Primary.Bounds, primary.Bounds);
        Assert.Equal(1.5, primary.DpiScale);
        Assert.Contains(monitors, monitor => monitor.Bounds == Secondary.Bounds && monitor.DpiScale == 1.0 && !monitor.IsPrimary);
    }

    [Fact]
    public void Parse_SkipsMalformedParts()
    {
        var monitors = ScreenLayoutKey.Parse("garbage|1920x1080@0,0*1.25|10x@1,2*3");

        var monitor = Assert.Single(monitors);
        Assert.Equal(new PixelRect(0, 0, 1920, 1080), monitor.Bounds);
    }
}
