using System.Windows;
using System.Windows.Threading;
using GlassFences.Glass;
using GlassFences.Interop;
using GlassFences.Models;
using GlassFences.ViewModels;
using GlassFences.Views;
using Microsoft.Win32;

namespace GlassFences.Services;

/// <summary>Creates, positions and tracks the fence windows described by the configuration.</summary>
internal sealed class FenceManager : IFenceHost, IDisposable
{
    private const double DefaultWidthDip = 340;
    private const double DefaultHeightDip = 260;
    private const double FenceGapDip = 12;

    private readonly AppConfig _config;
    private readonly DesktopAttacher _attacher;
    private readonly IIconLoader _iconLoader;
    private readonly Action _requestSave;
    private readonly Dictionary<Guid, FenceWindow> _windows = new();
    private bool _isDisposing;
    private bool _areFencesHidden;

    public FenceManager(
        AppConfig config, DesktopAttacher attacher, IIconLoader iconLoader, ShellContextMenu shellMenu, GlassEnvironment glass, Action requestSave)
    {
        _config = config;
        _attacher = attacher;
        _iconLoader = iconLoader;
        ShellMenu = shellMenu;
        Glass = glass;
        _requestSave = requestSave;
        CurrentLayoutKey = ScreenLayoutKey.Compute(MonitorService.GetMonitors());
    }

    /// <inheritdoc />
    public ShellContextMenu ShellMenu { get; }

    /// <inheritdoc />
    public GlassEnvironment Glass { get; }

    private double ConfiguredIconSize => AppSettings.ClampIconSize(_config.Settings.IconSize);

    /// <summary>Key of the screen configuration whose layout is currently applied.</summary>
    public string CurrentLayoutKey { get; private set; }

    /// <summary>Raised when a fence asks for the settings window.</summary>
    public event EventHandler? SettingsRequested;

    /// <summary>Opens a window for every configured fence.</summary>
    public void OpenAll()
    {
        foreach (var fence in _config.Fences)
        {
            Open(fence);
        }
    }

    /// <summary>Resizes the icons of every open fence to the size chosen in the settings.</summary>
    public void ApplyIconSize()
    {
        foreach (var window in _windows.Values)
        {
            window.ViewModel.IconSize = ConfiguredIconSize;
        }
    }

    /// <summary>Re-attaches every window to the desktop and reopens windows destroyed with the old desktop.</summary>
    public void ReattachAll()
    {
        _attacher.Refresh();
        foreach (var fence in _config.Fences.Where(fence => !_windows.ContainsKey(fence.Id)))
        {
            Open(fence);
        }
    }

    public void Dispose()
    {
        _isDisposing = true;
        foreach (var window in _windows.Values.ToList())
        {
            window.Close();
        }

        _windows.Clear();
    }

    private FenceWindow Open(FenceConfig fence)
    {
        // Set before the folder is read, so that the icons are loaded once, at the right size.
        var viewModel = new FenceViewModel(fence, _iconLoader) { IconSize = ConfiguredIconSize };
        var window = new FenceWindow(viewModel, this);

        nint hwnd = window.EnsureHandle();
        _attacher.Attach(hwnd);
        window.ApplyGlassBounds(GetBounds(fence));
        window.Show();
        DesktopAttacher.SendToBottom(hwnd);

        window.Closed += (_, _) => OnWindowClosed(fence, window, hwnd);
        _windows[fence.Id] = window;
        viewModel.Start();

        // A window reopened after an Explorer restart must respect a desktop hidden meanwhile.
        if (_areFencesHidden && !fence.IsAlwaysVisible)
        {
            window.SetHiddenByToggle(true);
        }

        return window;
    }

    private void OnWindowClosed(FenceConfig fence, FenceWindow window, nint hwnd)
    {
        _attacher.Detach(hwnd);
        window.ViewModel.Dispose();
        if (_windows.TryGetValue(fence.Id, out var current) && current == window)
        {
            _windows.Remove(fence.Id);
        }

        // A window closed by someone else (typically destroyed together with a crashed Explorer) comes back.
        if (!_isDisposing && _config.Fences.Contains(fence))
        {
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, () =>
            {
                if (!_isDisposing && !_windows.ContainsKey(fence.Id))
                {
                    Open(fence);
                }
            });
        }
    }


    /// <inheritdoc />
    public void CreateFence(NativePoint? location) => CreateFenceAt(GetNewFenceBounds(location));

    /// <summary>
    /// Creates a fence beside <paramref name="window"/> (in physical pixels), where that window does not hide it.
    /// Returns false, without creating anything, when its screen has no room beside it.
    /// </summary>
    public bool TryCreateFenceBeside(PixelRect window)
    {
        var monitor = MonitorService.GetMonitorForPoint(window.CenterX, window.CenterY);
        var bounds = FencePlacement.FindBeside(
            window, monitor.WorkArea, (int)(DefaultWidthDip * monitor.DpiScale), (int)(DefaultHeightDip * monitor.DpiScale));
        if (bounds is null)
        {
            return false;
        }

        CreateFenceAt(bounds.Value);
        return true;
    }

    private void CreateFenceAt(PixelRect bounds)
    {
        string root = _config.Settings.FencesRootFolder ?? AppPaths.DefaultFencesRoot;
        string title = FenceNaming.GetUniqueTitle(_config.Fences.Select(fence => fence.Title));
        string folder = FenceNaming.GetAvailablePath(root, FenceNaming.ToFolderName(title), Directory.Exists);
        try
        {
            Directory.CreateDirectory(folder);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            ErrorLog.Write($"Creating fence folder '{folder}'", exception);
            MessageBox.Show($"Impossible de créer le dossier de la fence :\n{folder}\n\n{exception.Message}",
                "GlassFences", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        AddFence(title, folder, bounds).BeginTitleEdit();
    }

    /// <inheritdoc />
    public void CreateFenceFromFolder(NativePoint? location)
    {
        string? folder = PickFolder("Choisir le dossier à afficher dans la nouvelle fence", null);
        if (folder is not null)
        {
            AddFence(Path.GetFileName(folder) is { Length: > 0 } name ? name : folder, folder, GetNewFenceBounds(location));
        }
    }

    /// <inheritdoc />
    public void RenameFence(Guid fenceId, string title)
    {
        if (!_windows.TryGetValue(fenceId, out var window) || string.IsNullOrWhiteSpace(title))
        {
            return;
        }

        var viewModel = window.ViewModel;
        string previousTitle = viewModel.Title;
        viewModel.Title = title.Trim();
        TryRenameManagedFolder(viewModel, previousTitle);
        _requestSave();
    }

    /// <inheritdoc />
    public void SetFenceRolledUp(Guid fenceId, bool isRolledUp)
    {
        if (_config.Fences.FirstOrDefault(candidate => candidate.Id == fenceId) is { } fence && fence.IsRolledUp != isRolledUp)
        {
            fence.IsRolledUp = isRolledUp;
            _requestSave();
        }
    }

    /// <inheritdoc />
    public void SetFenceAlwaysVisible(Guid fenceId, bool isAlwaysVisible)
    {
        if (_config.Fences.FirstOrDefault(candidate => candidate.Id == fenceId) is not { } fence || fence.IsAlwaysVisible == isAlwaysVisible)
        {
            return;
        }

        fence.IsAlwaysVisible = isAlwaysVisible;
        if (_windows.TryGetValue(fenceId, out var window))
        {
            window.SetHiddenByToggle(_areFencesHidden && !isAlwaysVisible);
        }

        _requestSave();
    }

    /// <summary>Hides (or shows) every fence that is not marked "always visible".</summary>
    public void SetFencesHidden(bool isHidden)
    {
        _areFencesHidden = isHidden;
        foreach (var fence in _config.Fences)
        {
            if (_windows.TryGetValue(fence.Id, out var window))
            {
                window.SetHiddenByToggle(isHidden && !fence.IsAlwaysVisible);
            }
        }
    }

    /// <inheritdoc />
    public void ChangeFenceFolder(Guid fenceId)
    {
        if (_windows.TryGetValue(fenceId, out var window)
            && PickFolder($"Choisir le dossier affiché par « {window.ViewModel.Title} »", window.ViewModel.FolderPath) is { } folder)
        {
            window.ViewModel.ChangeFolder(folder);
            _requestSave();
        }
    }

    /// <inheritdoc />
    public void DeleteFence(Guid fenceId)
    {
        var fence = _config.Fences.FirstOrDefault(candidate => candidate.Id == fenceId);
        if (fence is null)
        {
            return;
        }

        var answer = MessageBox.Show(
            $"Supprimer la fence « {fence.Title} » ?\n\nLe dossier « {fence.FolderPath} » et son contenu ne sont pas supprimés.",
            "GlassFences", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
        if (answer != MessageBoxResult.Yes)
        {
            return;
        }

        _config.Fences.Remove(fence);
        foreach (var layout in _config.Layouts.Values)
        {
            layout.FenceBounds.Remove(fenceId);
        }

        if (_windows.Remove(fenceId, out var window))
        {
            window.Close();
        }

        _requestSave();
    }

    /// <inheritdoc />
    public void ShowSettings() => SettingsRequested?.Invoke(this, EventArgs.Empty);

    private FenceWindow AddFence(string title, string folder, PixelRect bounds)
    {
        var fence = new FenceConfig { Title = title, FolderPath = folder };
        _config.Fences.Add(fence);
        GetOrCreateLayout(CurrentLayoutKey).FenceBounds[fence.Id] = bounds;
        _requestSave();
        return Open(fence);
    }

    /// <summary>Bounds of a new fence: around <paramref name="location"/>, or cascaded on the primary monitor.</summary>
    private PixelRect GetNewFenceBounds(NativePoint? location) =>
        location is { } point ? CreateBoundsAround(point) : CreateDefaultBounds(_config.Fences.Count);

    private static PixelRect CreateBoundsAround(NativePoint point)
    {
        var monitor = MonitorService.GetMonitorForPoint(point.X, point.Y);
        int width = (int)(DefaultWidthDip * monitor.DpiScale);
        int height = (int)(DefaultHeightDip * monitor.DpiScale);
        return new PixelRect(point.X - width / 2, point.Y - 20, width, height).ClampInto(monitor.WorkArea);
    }

    /// <summary>Keeps the folder name in step with the title, only for a folder this application created.</summary>
    private void TryRenameManagedFolder(FenceViewModel viewModel, string previousTitle)
    {
        string root = _config.Settings.FencesRootFolder ?? AppPaths.DefaultFencesRoot;
        string folder = viewModel.FolderPath;
        if (!string.Equals(Path.GetDirectoryName(folder), Path.TrimEndingDirectorySeparator(root), StringComparison.OrdinalIgnoreCase)
            || !string.Equals(Path.GetFileName(folder), FenceNaming.ToFolderName(previousTitle), StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string target = Path.Combine(root, FenceNaming.ToFolderName(viewModel.Title));
        if (string.Equals(target, folder, StringComparison.OrdinalIgnoreCase) || Directory.Exists(target) || File.Exists(target))
        {
            return;
        }

        try
        {
            // A rename inside the same parent folder: atomic, no file is copied or deleted.
            Directory.Move(folder, target);
            viewModel.ChangeFolder(target);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            ErrorLog.Write($"Renaming fence folder '{folder}'", exception);
        }
    }

    private static string? PickFolder(string title, string? initialFolder)
    {
        var dialog = new OpenFolderDialog { Title = title, Multiselect = false };
        if (initialFolder is not null && Directory.Exists(initialFolder))
        {
            dialog.InitialDirectory = initialFolder;
        }

        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    private PixelRect GetBounds(FenceConfig fence)
    {
        var layout = GetOrCreateLayout(CurrentLayoutKey);
        if (layout.FenceBounds.TryGetValue(fence.Id, out var bounds) && !bounds.IsEmpty)
        {
            // A hand-edited or outdated position must not leave the fence out of reach.
            var visible = LayoutMapper.EnsureVisible(bounds, MonitorService.GetMonitors());
            layout.FenceBounds[fence.Id] = visible;
            return visible;
        }

        bounds = CreateDefaultBounds(_config.Fences.IndexOf(fence));
        layout.FenceBounds[fence.Id] = bounds;
        return bounds;
    }

    private static PixelRect CreateDefaultBounds(int index)
    {
        var primary = MonitorService.GetMonitors()[0];
        double scale = primary.DpiScale;
        int width = (int)(DefaultWidthDip * scale);
        int height = (int)(DefaultHeightDip * scale);
        int offset = (int)((40 + 36 * Math.Max(0, index)) * scale);
        return new PixelRect(primary.WorkArea.X + offset, primary.WorkArea.Y + offset, width, height)
            .ClampInto(primary.WorkArea);
    }

    /// <inheritdoc />
    public SnapContext GetSnapContext(Guid movingFenceId, double dpiScale)
    {
        var settings = _config.Settings;
        var others = _windows
            .Where(pair => pair.Key != movingFenceId && pair.Value.IsVisible)
            .Select(pair => pair.Value.GetGlassBounds())
            .ToList();
        var workAreas = MonitorService.GetMonitors().Select(monitor => monitor.WorkArea).ToList();
        var options = new SnapOptions(
            (int)Math.Round(settings.SnapDistance * dpiScale),
            (int)Math.Round(settings.GridSize * dpiScale),
            (int)Math.Round(FenceGapDip * dpiScale));
        return new SnapContext(settings.IsSnappingEnabled, others, workAreas, options);
    }

    /// <inheritdoc />
    public void CommitBounds(Guid fenceId, PixelRect bounds)
    {
        if (bounds.IsEmpty)
        {
            return;
        }

        GetOrCreateLayout(CurrentLayoutKey).FenceBounds[fenceId] = bounds;
        _config.LastLayoutKey = CurrentLayoutKey;
        _requestSave();
    }

    /// <summary>Returns true when the monitors, their arrangement or their DPI differ from the applied layout.</summary>
    public bool HasScreenConfigurationChanged() => ScreenLayoutKey.Compute(MonitorService.GetMonitors()) != CurrentLayoutKey;

    /// <summary>
    /// Switches to the layout of the current screen configuration, deriving it from the previous one the first time
    /// this configuration is seen. Returns true when the layout changed.
    /// </summary>
    public bool RefreshScreenLayout()
    {
        string key = ScreenLayoutKey.Compute(MonitorService.GetMonitors());
        if (key == CurrentLayoutKey)
        {
            return false;
        }

        string previousKey = CurrentLayoutKey;
        CurrentLayoutKey = key;
        EnsureLayout(key, previousKey);
        _config.LastLayoutKey = key;

        foreach (var fence in _config.Fences)
        {
            if (_windows.TryGetValue(fence.Id, out var window))
            {
                window.ApplyGlassBounds(GetBounds(fence));
            }
        }

        _requestSave();
        return true;
    }

    private ScreenLayout GetOrCreateLayout(string key) => EnsureLayout(key, _config.LastLayoutKey);

    /// <summary>Returns the layout of <paramref name="key"/>, creating it from the closest known layout if missing.</summary>
    private ScreenLayout EnsureLayout(string key, string? preferredSourceKey)
    {
        if (_config.Layouts.TryGetValue(key, out var layout))
        {
            return layout;
        }

        layout = new ScreenLayout();
        if (LayoutMapper.SelectSource(_config.Layouts, preferredSourceKey) is { } source)
        {
            layout.FenceBounds = LayoutMapper.Map(source.Value.FenceBounds, ScreenLayoutKey.Parse(source.Key), MonitorService.GetMonitors());
        }

        _config.Layouts[key] = layout;
        return layout;
    }
}
