using System.Windows.Threading;
using GlassFences.Models;
using GlassFences.Services;

namespace GlassFences;

/// <summary>Composition root: creates the services, wires their events and owns their lifetime.</summary>
internal sealed class AppHost : IDisposable
{
    private static readonly TimeSpan SaveDelay = TimeSpan.FromMilliseconds(400);
    private static readonly TimeSpan DesktopCheckInterval = TimeSpan.FromSeconds(3);

    private readonly ConfigService _configService;
    private readonly AppConfig _config;
    private readonly DesktopAttacher _attacher = new();
    private readonly ShellMessageWindow _messageWindow;
    private readonly ShellIconLoader _iconLoader = new(Dispatcher.CurrentDispatcher);
    private readonly ShellContextMenu _shellMenu = new();
    private readonly FenceManager _fenceManager;
    private readonly DispatcherTimer _saveTimer;
    private readonly DispatcherTimer _desktopCheckTimer;

    public AppHost(AppPaths paths, string messageWindowTitle)
    {
        _configService = new ConfigService(paths.ConfigFilePath);
        _config = _configService.Load();

        _saveTimer = new DispatcherTimer { Interval = SaveDelay };
        _saveTimer.Tick += (_, _) => SaveNow();

        // Explorer can move the desktop icons to a new window (wallpaper transitions) without any broadcast.
        _desktopCheckTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = DesktopCheckInterval };
        _desktopCheckTimer.Tick += (_, _) => _fenceManager!.ReattachAll();

        _messageWindow = new ShellMessageWindow(messageWindowTitle);
        _fenceManager = new FenceManager(_config, _attacher, _iconLoader, _shellMenu, RequestSave);

        _messageWindow.ShellRestarted += (_, _) => _fenceManager.ReattachAll();
        _messageWindow.CommandReceived += (_, command) => HandleCommand(command);
    }

    /// <summary>Shows the fences and runs the optional start-up command.</summary>
    public void Start(string? command)
    {
        _fenceManager.OpenAll();
        _desktopCheckTimer.Start();
        if (command is not null)
        {
            HandleCommand(command);
        }
    }

    /// <summary>Schedules a debounced save of the configuration.</summary>
    public void RequestSave()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    /// <summary>Saves the configuration immediately.</summary>
    public void SaveNow()
    {
        _saveTimer.Stop();
        try
        {
            _configService.Save(_config);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            ErrorLog.Write("Saving configuration", exception);
        }
    }

    public void Dispose()
    {
        _desktopCheckTimer.Stop();
        SaveNow();
        _fenceManager.Dispose();
        _messageWindow.Dispose();
        _iconLoader.Dispose();
        _shellMenu.Dispose();
    }

    private void HandleCommand(string command)
    {
        // Commands are wired as features are added (for example "new-fence").
    }
}
