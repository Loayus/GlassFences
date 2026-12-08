using System.Windows.Threading;
using GlassFences.Models;
using GlassFences.ViewModels;
using GlassFences.Views;

namespace GlassFences.Services;

/// <summary>Creates, positions and tracks the fence windows described by the configuration.</summary>
internal sealed class FenceManager : IDisposable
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

    public FenceManager(AppConfig config, DesktopAttacher attacher, IIconLoader iconLoader, Action requestSave)
    {
        _config = config;
        _attacher = attacher;
        _iconLoader = iconLoader;
        _requestSave = requestSave;
        CurrentLayoutKey = ScreenLayoutKey.Compute(MonitorService.GetMonitors());
    }

    /// <summary>Key of the screen configuration whose layout is currently applied.</summary>
    public string CurrentLayoutKey { get; private set; }

    /// <summary>Opens a window for every configured fence.</summary>
    public void OpenAll()
    {
        foreach (var fence in _config.Fences)
        {
            Open(fence);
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

    private void Open(FenceConfig fence)
    {
        var viewModel = new FenceViewModel(fence, _iconLoader);
        var window = new FenceWindow { DataContext = viewModel };

        nint hwnd = window.EnsureHandle();
        _attacher.Attach(hwnd);
        window.ApplyGlassBounds(GetBounds(fence));
        window.Show();
        DesktopAttacher.SendToBottom(hwnd);

        window.SnapContextProvider = dpiScale => CreateSnapContext(fence.Id, dpiScale);
        window.GlassBoundsCommitted += (_, _) => SaveBounds(fence.Id, window.GetGlassBounds());
        window.Closed += (_, _) => OnWindowClosed(fence, window, hwnd);
        _windows[fence.Id] = window;
        viewModel.Start();
    }

    private void OnWindowClosed(FenceConfig fence, FenceWindow window, nint hwnd)
    {
        _attacher.Detach(hwnd);
        window.ViewModel?.Dispose();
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

    private PixelRect GetBounds(FenceConfig fence)
    {
        var layout = GetOrCreateLayout(CurrentLayoutKey);
        if (layout.FenceBounds.TryGetValue(fence.Id, out var bounds) && !bounds.IsEmpty)
        {
            return bounds;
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

    private SnapContext CreateSnapContext(Guid movingFenceId, double dpiScale)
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

    private void SaveBounds(Guid fenceId, PixelRect bounds)
    {
        if (bounds.IsEmpty)
        {
            return;
        }

        GetOrCreateLayout(CurrentLayoutKey).FenceBounds[fenceId] = bounds;
        _config.LastLayoutKey = CurrentLayoutKey;
        _requestSave();
    }

    private ScreenLayout GetOrCreateLayout(string key)
    {
        if (!_config.Layouts.TryGetValue(key, out var layout))
        {
            layout = new ScreenLayout();
            _config.Layouts[key] = layout;
        }

        return layout;
    }
}
