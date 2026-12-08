using System.Security;
using System.Windows;
using System.Windows.Threading;
using GlassFences.Glass;
using GlassFences.Interop;
using GlassFences.Models;
using GlassFences.Services;

namespace GlassFences;

/// <summary>Composition root: creates the services, wires their events and owns their lifetime.</summary>
internal sealed class AppHost : IDisposable
{
    private static readonly TimeSpan SaveDelay = TimeSpan.FromMilliseconds(400);
    private static readonly TimeSpan DesktopCheckInterval = TimeSpan.FromSeconds(3);

    /// <summary>
    /// Used while Explorer has no desktop yet (at logon, or while it restarts), so that the fences are attached as
    /// soon as it appears.
    /// </summary>
    private static readonly TimeSpan DesktopWaitInterval = TimeSpan.FromMilliseconds(400);

    /// <summary>Windows sends several notifications while monitors are reconfigured: wait until things settle.</summary>
    private static readonly TimeSpan ScreenSettleDelay = TimeSpan.FromSeconds(1.5);

    private readonly AppPaths _paths;
    private readonly ConfigService _configService;
    private readonly AppConfig _config;
    private readonly DesktopAttacher _attacher = new();
    private readonly ShellMessageWindow _messageWindow;
    private readonly ShellIconLoader _iconLoader = new(Dispatcher.CurrentDispatcher);
    private readonly ShellContextMenu _shellMenu = new();
    private readonly GlassEnvironment _glass = new();
    private readonly FenceManager _fenceManager;
    private readonly DesktopVisibilityController _desktopVisibility;
    private readonly DispatcherTimer _saveTimer;
    private readonly DispatcherTimer _desktopCheckTimer;
    private readonly DispatcherTimer _screenChangeTimer;
    private DesktopDoubleClickWatcher? _doubleClickWatcher;

    public AppHost(AppPaths paths, string messageWindowTitle)
    {
        _paths = paths;
        _configService = new ConfigService(paths.ConfigFilePath);
        _config = _configService.Load();

        _saveTimer = new DispatcherTimer { Interval = SaveDelay };
        _saveTimer.Tick += (_, _) => SaveNow();

        // Explorer can move the desktop icons to a new window (wallpaper transitions) without any broadcast.
        _desktopCheckTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = DesktopCheckInterval };
        _desktopCheckTimer.Tick += (_, _) => OnDesktopCheck();

        _screenChangeTimer = new DispatcherTimer { Interval = ScreenSettleDelay };
        _screenChangeTimer.Tick += (_, _) => ApplyScreenChange();

        _messageWindow = new ShellMessageWindow(messageWindowTitle);
        _fenceManager = new FenceManager(_config, _attacher, _iconLoader, _shellMenu, _glass, RequestSave);
        _desktopVisibility = new DesktopVisibilityController(_fenceManager);

        _messageWindow.ShellRestarted += (_, _) =>
        {
            _fenceManager.ReattachAll();
            _glass.RefreshBackdrop();
            _desktopVisibility.ReapplyAfterShellRestart();
        };
        _messageWindow.WallpaperChanged += (_, _) => _glass.RefreshBackdrop();
        _messageWindow.DisplayChanged += (_, _) =>
        {
            _glass.RefreshBackdrop();
            ScheduleScreenChange();
        };
        _messageWindow.SettingChanged += (_, _) =>
        {
            _glass.RefreshTheme();
            ScheduleScreenChange();
        };
        _messageWindow.CommandReceived += (_, command) => HandleCommand(command);
        _glass.Changed += (_, _) => ApplyThemeResources(_glass.Theme);
    }

    /// <summary>Shows the fences and runs the optional start-up command.</summary>
    public void Start(string? command)
    {
        ApplyStartupRegistration(isUserChange: false);
        ApplyDesktopMenuRegistration();
        _glass.SetStyle(GlassStyle.FromSettings(_config.Settings));
        _glass.Start();
        ApplyThemeResources(_glass.Theme);
        if (!_paths.IsCustomConfigDirectory)
        {
            DesktopIcons.RestoreIfLeftHidden();
        }

        _fenceManager.OpenAll();
        StartDoubleClickWatcher();
        UpdateDesktopCheckInterval();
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
        _screenChangeTimer.Stop();
        _doubleClickWatcher?.Dispose();
        _desktopVisibility.RestoreIcons();
        SaveNow();
        _fenceManager.Dispose();
        _messageWindow.Dispose();
        _iconLoader.Dispose();
        _shellMenu.Dispose();
        _glass.Dispose();
    }

    private void OnDesktopCheck()
    {
        bool hadDesktop = _attacher.Host != 0;
        _fenceManager.ReattachAll();
        if (!hadDesktop && _attacher.Host != 0)
        {
            // The wallpaper could not be read before Explorer was ready.
            _glass.RefreshBackdrop();
        }

        UpdateDesktopCheckInterval();

        // DPI changes made in the Settings app do not always come with a broadcast.
        if (_fenceManager.HasScreenConfigurationChanged())
        {
            ScheduleScreenChange();
        }
    }

    private void UpdateDesktopCheckInterval()
    {
        var interval = _attacher.Host == 0 ? DesktopWaitInterval : DesktopCheckInterval;
        if (_desktopCheckTimer.Interval != interval)
        {
            _desktopCheckTimer.Interval = interval;
        }
    }

    private void ScheduleScreenChange()
    {
        // Restarting the timer on every notification applies the change once things have settled.
        _screenChangeTimer.Stop();
        _screenChangeTimer.Start();
    }

    private void ApplyScreenChange()
    {
        _screenChangeTimer.Stop();
        if (_fenceManager.RefreshScreenLayout())
        {
            _glass.RefreshBackdrop();
        }
    }

    /// <summary>Lets a double click on an empty area of the desktop hide or show the icons and fences.</summary>
    private void StartDoubleClickWatcher()
    {
        // Test instances (custom configuration folder) must not react to clicks on the user's real desktop.
        if (!_config.Settings.IsDoubleClickHideEnabled || _paths.IsCustomConfigDirectory)
        {
            return;
        }

        _doubleClickWatcher = new DesktopDoubleClickWatcher(Dispatcher.CurrentDispatcher);
        _doubleClickWatcher.EmptyDesktopDoubleClicked += (_, _) => _desktopVisibility.Toggle();
    }

    /// <summary>Updates the brushes of menus, tooltips and dialogs to the current Windows theme.</summary>
    private static void ApplyThemeResources(GlassTheme theme) => ThemeResources.Apply(Application.Current.Resources, theme);

    private void HandleCommand(string command)
    {
        if (command == CommandLineOptions.NewFenceCommand)
        {
            User32.GetCursorPos(out var cursor);
            _fenceManager.CreateFence(cursor);
        }
    }

    /// <summary>Adds or removes the logon entry to match the settings.</summary>
    /// <param name="isUserChange">
    /// True when the user just changed the option in the application, which then prevails over a choice made in the
    /// Task Manager.
    /// </param>
    private void ApplyStartupRegistration(bool isUserChange)
    {
        // Test instances (custom configuration folder) must not register themselves at logon.
        if (_paths.IsCustomConfigDirectory || Environment.ProcessPath is not { } executablePath)
        {
            return;
        }

        try
        {
            if (_config.Settings.IsStartWithWindowsEnabled)
            {
                StartupRegistration.ForCurrentUser.Register(executablePath, shouldOverrideUserChoice: isUserChange);
            }
            else
            {
                StartupRegistration.ForCurrentUser.Unregister();
            }
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or SecurityException or IOException)
        {
            ErrorLog.Write("Updating the logon entry", exception);
        }
    }

    /// <summary>Adds or removes the desktop menu entry to match the settings.</summary>
    private void ApplyDesktopMenuRegistration()
    {
        // Test instances (custom configuration folder) must not touch the user's real desktop menu.
        if (_paths.IsCustomConfigDirectory || Environment.ProcessPath is not { } executablePath)
        {
            return;
        }

        try
        {
            if (_config.Settings.IsDesktopMenuEnabled)
            {
                DesktopContextMenuRegistration.Register(executablePath);
            }
            else
            {
                DesktopContextMenuRegistration.Unregister();
            }
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or SecurityException or IOException)
        {
            ErrorLog.Write("Updating the desktop context menu", exception);
        }
    }
}
