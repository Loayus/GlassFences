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
}
