using System.Windows.Media;
using System.Windows.Threading;
using GlassFences.Models;

namespace GlassFences.Glass;

/// <summary>
/// Everything a glass surface depends on: the frosted wallpaper, the Windows appearance settings and the user's
/// glass style.
/// </summary>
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

    /// <summary>The Windows appearance settings, with the light or dark choice of <see cref="Style"/> applied.</summary>
    public GlassTheme Theme => ApplyAppearance(_themeService.Current, Style.Appearance);

    /// <summary>The user's glass style.</summary>
    public GlassStyle Style { get; private set; } = GlassStyle.Default;

    /// <summary>Colour of the tint chosen by the user, or null for the neutral tint of the theme.</summary>
    public Color? TintColor => GlassTint.Resolve(Style.Tint, Theme.AccentColor);

    /// <summary>Raised on the UI thread when the backdrop, the theme or the style changes.</summary>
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

    /// <summary>Changes the glass style and redraws every surface.</summary>
    public void SetStyle(GlassStyle style)
    {
        if (style == Style)
        {
            return;
        }

        Style = style;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose() => _backdropService.Dispose();

    /// <summary>Forces the light or dark theme; high contrast themes keep their own colours either way.</summary>
    internal static GlassTheme ApplyAppearance(GlassTheme theme, AppearanceMode appearance) => appearance switch
    {
        AppearanceMode.Light => theme with { IsLight = true },
        AppearanceMode.Dark => theme with { IsLight = false },
        _ => theme,
    };
}
