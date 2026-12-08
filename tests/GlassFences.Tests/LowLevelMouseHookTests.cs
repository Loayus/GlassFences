using GlassFences.Services;

namespace GlassFences.Tests;

public class LowLevelMouseHookTests
{
    [Fact]
    public void Dispose_StopsTheHookThread()
    {
        var hook = new LowLevelMouseHook((_, _) => { });
        Assert.True(hook.IsRunning);

        hook.Dispose();

        Assert.False(hook.IsRunning);
    }
}
