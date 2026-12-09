using System.Windows;
using System.Windows.Threading;
using GlassFences.Services;

namespace GlassFences;

/// <summary>Application entry point: enforces a single instance, then hands over to <see cref="AppHost"/>.</summary>
public partial class App : Application
{
    private SingleInstanceService? _singleInstance;
    private AppHost? _host;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var options = CommandLineOptions.Parse(e.Args);
        var paths = new AppPaths(options.ConfigDirectory);
        ErrorLog.Initialize(paths.ConfigDirectory);
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        _singleInstance = new SingleInstanceService(paths);
        if (!_singleInstance.TryAcquire())
        {
            // Launching the executable again while it runs shows its settings, the only window it has.
            string? command = options.Command ?? (options.IsStartupLaunch ? null : CommandLineOptions.SettingsCommand);
            if (command is not null)
            {
                _singleInstance.ForwardCommand(command);
            }

            Shutdown();
            return;
        }

        _host = new AppHost(paths, _singleInstance.MessageWindowTitle);
        _host.Start(options.Command);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        // A desktop companion must not vanish on an unexpected error: log it and keep running.
        ErrorLog.Write("Unhandled UI exception", e.Exception);
        e.Handled = true;
    }
}
