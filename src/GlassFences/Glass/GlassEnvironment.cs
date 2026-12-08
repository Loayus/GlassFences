using System.Windows.Threading;

namespace GlassFences.Glass;

/// <summary>Everything a glass surface depends on: the frosted wallpaper and the Windows appearance settings.</summary>
internal sealed class GlassEnvironment : IDisposable
{
    private readonly WallpaperBackdropService _backdropService = new();
    private readonly ThemeService _themeService = new();

    public GlassEnvironment()
    {
        _backdropService.Changed += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
        _themeService.Changed += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The frosted wallpaper, or null while it is not available.</summary>
    public WallpaperBackdrop? Backdrop => _backdropService.Current;

    /// <summary>The current Windows appearance settings.</summary>
    public GlassTheme Theme => _themeService.Current;

    /// <summary>Raised on the UI thread when the backdrop or the theme changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Builds the first backdrop and starts watching the wallpaper.</summary>
    public void Start() => _backdropService.Start();

    /// <summary>Rebuilds the backdrop (wallpaper, display or Explorer change).</summary>
    public void RefreshBackdrop() => _backdropService.Refresh();

    /// <summary>Reads the appearance settings again after a WM_SETTINGCHANGE broadcast.</summary>
    public void RefreshTheme()
    {
        // WPF refreshes its cached system values (high contrast, system colours) on the same broadcast:
        // read them only once it had the chance to do so.
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, _themeService.Refresh);
    }

    public void Dispose() => _backdropService.Dispose();
}
