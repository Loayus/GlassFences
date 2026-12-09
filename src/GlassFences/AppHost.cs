using System.Security;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using GlassFences.Glass;
using GlassFences.Interop;
using GlassFences.Models;
using GlassFences.Services;
using GlassFences.ViewModels;
using GlassFences.Views;

namespace GlassFences;

/// <summary>Composition root: creates the services, wires their events and owns their lifetime.</summary>
internal sealed class AppHost : IDisposable, ITrayMenuHost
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
    private SettingsWindow? _settingsWindow;
    private TrayIcon? _trayIcon;

    public AppHost(AppPaths paths, string messageWindowTitle)
    {
        _paths = paths;
        _configService = new ConfigService(paths.ConfigFilePath);
        _config = _configService.Load();
        if (paths.IsCustomConfigDirectory)
        {
            // A test instance leaves the real desktop alone, the folders of its fences included.
            _config.Settings.FencesRootFolder ??= Path.Combine(paths.ConfigDirectory, "Fences");
        }

        _saveTimer = new DispatcherTimer { Interval = SaveDelay };
        _saveTimer.Tick += (_, _) => SaveNow();

        // Explorer can move the desktop icons to a new window (wallpaper transitions) without any broadcast.
        _desktopCheckTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = DesktopCheckInterval };
        _desktopCheckTimer.Tick += (_, _) => OnDesktopCheck();

        _screenChangeTimer = new DispatcherTimer { Interval = ScreenSettleDelay };
        _screenChangeTimer.Tick += (_, _) => ApplyScreenChange();

        _messageWindow = new ShellMessageWindow(messageWindowTitle);
        _fenceManager = new FenceManager(_config, _attacher, _iconLoader, _shellMenu, _glass, RequestSave);
        _desktopVisibility = new DesktopVisibilityController(_fenceManager, canChangeDesktopIcons: !paths.IsCustomConfigDirectory);
        _fenceManager.SettingsRequested += (_, _) => ShowSettings();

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

            // Before the fences watch their folders.
            if (FenceFolderMigration.Run(_config, AppPaths.LegacyFencesRoot, AppPaths.DefaultFencesRoot))
            {
                RequestSave();
            }
        }

        _fenceManager.OpenAll();
        _trayIcon = new TrayIcon(this);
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
        _trayIcon?.Dispose();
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

    IReadOnlyList<FenceConfig> ITrayMenuHost.Fences => _config.Fences;

    bool ITrayMenuHost.IsDesktopHidden => _desktopVisibility.IsHidden;

    void ITrayMenuHost.CreateFence() => _fenceManager.CreateFence(null);

    void ITrayMenuHost.CreateFenceFromFolder() => _fenceManager.CreateFenceFromFolder(null);

    void ITrayMenuHost.RenameFence(Guid fenceId)
    {
        if (_config.Fences.FirstOrDefault(fence => fence.Id == fenceId) is not { } fence)
        {
            return;
        }

        var dialog = new TextInputDialog("Renommer la fence", "Nouveau nom de la fence :", fence.Title, "Renommer",
            title => title.Length == 0 ? "Le nom ne peut pas être vide." : null);
        if (dialog.ShowNearCursor() is { } newTitle && newTitle != fence.Title)
        {
            _fenceManager.RenameFence(fenceId, newTitle);
        }
    }

    void ITrayMenuHost.OpenFenceFolder(Guid fenceId)
    {
        if (_config.Fences.FirstOrDefault(fence => fence.Id == fenceId) is { } fence && Directory.Exists(fence.FolderPath))
        {
            ShellLauncher.Open(fence.FolderPath, 0);
        }
    }

    void ITrayMenuHost.DeleteFence(Guid fenceId) => _fenceManager.DeleteFence(fenceId);

    void ITrayMenuHost.ToggleDesktopHidden() => _desktopVisibility.Toggle();

    void ITrayMenuHost.ShowSettings() => ShowSettings();

    void ITrayMenuHost.Exit() => Application.Current.Shutdown();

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
        switch (command)
        {
            case CommandLineOptions.NewFenceCommand:
                User32.GetCursorPos(out var cursor);
                _fenceManager.CreateFence(cursor);
                break;
            case CommandLineOptions.SettingsCommand:
                ShowSettings();
                break;
        }
    }

    /// <summary>Opens the settings window, or brings it to the front when it is already open.</summary>
    private void ShowSettings()
    {
        if (_settingsWindow is not null)
        {
            if (_settingsWindow.WindowState == WindowState.Minimized)
            {
                _settingsWindow.WindowState = WindowState.Normal;
            }

            _settingsWindow.Activate();
            return;
        }

        var theme = _glass.Theme;
        var viewModel = new SettingsViewModel(
            _config.Settings,
            theme.AccentColor,
            theme.IsLight ? GlassPalette.DefaultLightOpacity : GlassPalette.DefaultDarkOpacity,
            IsStartupDisabledByWindows,
            OnSettingsChanged,
            CreateFenceFromSettings);
        _settingsWindow = new SettingsWindow(viewModel, _glass, _iconLoader, _paths.ConfigDirectory);
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    /// <summary>
    /// Creates a fence beside the settings window. Fences stay under the other windows, so when the screen has no room
    /// beside it, the window is minimized to show the new fence and its title, ready to be typed.
    /// </summary>
    private void CreateFenceFromSettings()
    {
        if (_settingsWindow is null)
        {
            return;
        }

        User32.GetWindowRect(new WindowInteropHelper(_settingsWindow).Handle, out var rect);
        if (!_fenceManager.TryCreateFenceBeside(PixelRect.FromEdges(rect.Left, rect.Top, rect.Right, rect.Bottom)))
        {
            _settingsWindow.WindowState = WindowState.Minimized;
            _fenceManager.CreateFence(null);
        }
    }

    /// <summary>Applies a change made in the settings window and saves it.</summary>
    private void OnSettingsChanged(SettingsArea area)
    {
        switch (area)
        {
            case SettingsArea.Startup:
                ApplyStartupRegistration(isUserChange: true);
                break;
            case SettingsArea.DesktopMenu:
                ApplyDesktopMenuRegistration();
                break;
            case SettingsArea.DoubleClickHide:
                RestartDoubleClickWatcher();
                break;
            case SettingsArea.Glass:
                _glass.SetStyle(GlassStyle.FromSettings(_config.Settings));
                break;
            case SettingsArea.IconSize:
                _fenceManager.ApplyIconSize();
                break;
        }

        RequestSave();
    }

    private void RestartDoubleClickWatcher()
    {
        _doubleClickWatcher?.Dispose();
        _doubleClickWatcher = null;

        // Without the double click, nothing would bring back what it hid.
        if (!_config.Settings.IsDoubleClickHideEnabled && _desktopVisibility.IsHidden)
        {
            _desktopVisibility.SetHidden(false);
        }

        StartDoubleClickWatcher();
    }

    private bool IsStartupDisabledByWindows()
    {
        if (_paths.IsCustomConfigDirectory)
        {
            return false;
        }

        try
        {
            return StartupRegistration.ForCurrentUser.IsDisabledByUser();
        }
        catch (Exception exception) when (exception is SecurityException or IOException)
        {
            ErrorLog.Write("Reading the state of the logon entry", exception);
            return false;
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
