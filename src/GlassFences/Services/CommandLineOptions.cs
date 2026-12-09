namespace GlassFences.Services;

/// <summary>Parsed command line arguments.</summary>
/// <param name="ConfigDirectory">Optional override of the configuration directory (<c>--config-dir</c>).</param>
/// <param name="Command">Optional command to run once started, or to forward to the running instance.</param>
/// <param name="IsStartupLaunch">True when launched by Windows at logon (<c>--startup</c>).</param>
internal sealed record CommandLineOptions(string? ConfigDirectory, string? Command, bool IsStartupLaunch)
{
    public const string NewFenceCommand = "new-fence";

    /// <summary>Opens the settings window; also sent to the running instance when the executable is launched again.</summary>
    public const string SettingsCommand = "settings";

    /// <summary>Parses the arguments; unknown arguments are ignored.</summary>
    public static CommandLineOptions Parse(IReadOnlyList<string> args)
    {
        string? configDirectory = null;
        string? command = null;
        bool isStartupLaunch = false;

        for (int index = 0; index < args.Count; index++)
        {
            switch (args[index].ToLowerInvariant())
            {
                case "--config-dir" when index + 1 < args.Count:
                    configDirectory = args[++index];
                    break;
                case "--new-fence":
                    command = NewFenceCommand;
                    break;
                case "--settings":
                    command = SettingsCommand;
                    break;
                case "--startup":
                    isStartupLaunch = true;
                    break;
            }
        }

        return new CommandLineOptions(configDirectory, command, isStartupLaunch);
    }
}
