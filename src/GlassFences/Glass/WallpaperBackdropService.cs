using System.Windows.Threading;
using GlassFences.Models;
using GlassFences.Services;

namespace GlassFences.Glass;

/// <summary>
/// Keeps an up to date <see cref="WallpaperBackdrop"/>. It is rebuilt on a background thread when the wallpaper,
/// its placement or the monitors change; a cheap periodic check also catches slideshows, which change the image
/// without any broadcast.
/// </summary>
internal sealed class WallpaperBackdropService : IDisposable
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(10);

    private readonly DispatcherTimer _checkTimer;
    private string? _signature;
    private int _generation;
    private bool _isDisposed;

    public WallpaperBackdropService()
    {
        _checkTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = CheckInterval };
        _checkTimer.Tick += (_, _) => RefreshIfChanged();
    }

    /// <summary>The latest backdrop, or null until the first one is built (or when it cannot be built).</summary>
    public WallpaperBackdrop? Current { get; private set; }

    /// <summary>Raised on the UI thread when <see cref="Current"/> changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Builds the first backdrop and starts watching for changes.</summary>
    public void Start()
    {
        RefreshIfChanged();
        _checkTimer.Start();
    }

    /// <summary>Rebuilds the backdrop, even if nothing seems to have changed.</summary>
    public void Refresh()
    {
        _signature = null;
        RefreshIfChanged();
    }

    public void Dispose()
    {
        _isDisposed = true;
        _checkTimer.Stop();
    }

    private async void RefreshIfChanged()
    {
        try
        {
            var info = WallpaperInfoReader.Read();
            var monitors = MonitorService.GetMonitors();
            var virtualBounds = monitors.Select(monitor => monitor.Bounds).Aggregate((first, second) => first.Union(second));
            double dpiScale = monitors[0].DpiScale;

            string signature = $"{info.GetSignature()}|{virtualBounds}|{dpiScale}";
            if (signature == _signature)
            {
                return;
            }

            _signature = signature;
            int generation = ++_generation;
            var backdrop = await Task.Run(() => WallpaperBackdropBuilder.Build(info, virtualBounds, dpiScale));

            // A newer request may have completed meanwhile; only the latest one wins.
            if (generation != _generation || _isDisposed)
            {
                return;
            }

            Current = backdrop;
            Changed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            // Without a backdrop fences fall back to an opaque surface. The signature is kept, so a broken image is
            // retried (and logged) only once the wallpaper or the screens change, not every few seconds.
            ErrorLog.Write("Building the wallpaper backdrop", exception);
        }
    }
}
