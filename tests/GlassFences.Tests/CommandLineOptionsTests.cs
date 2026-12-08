using GlassFences.Services;

namespace GlassFences.Tests;

public sealed class CommandLineOptionsTests
{
    [Fact]
    public void Parse_ReadsAllKnownArguments()
    {
        var options = CommandLineOptions.Parse(new[] { "--startup", "--config-dir", @"C:\Temp\gf", "--new-fence" });

        Assert.True(options.IsStartupLaunch);
        Assert.Equal(@"C:\Temp\gf", options.ConfigDirectory);
        Assert.Equal(CommandLineOptions.NewFenceCommand, options.Command);
    }

    [Fact]
    public void Parse_ReadsTheSettingsCommand()
    {
        var options = CommandLineOptions.Parse(new[] { "--SETTINGS" });

        Assert.Equal(CommandLineOptions.SettingsCommand, options.Command);
    }

    [Fact]
    public void Parse_IgnoresUnknownArgumentsAndMissingValues()
    {
        var options = CommandLineOptions.Parse(new[] { "--whatever", "--config-dir" });

        Assert.False(options.IsStartupLaunch);
        Assert.Null(options.ConfigDirectory);
        Assert.Null(options.Command);
    }
}
