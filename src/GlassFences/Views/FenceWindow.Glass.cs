using System.Windows;
using System.Windows.Media;
using GlassFences.Glass;

namespace GlassFences.Views;

/// <summary>Liquid Glass rendering: frosted wallpaper behind the fence, adaptive tint, rim and specular light.</summary>
internal partial class FenceWindow
{
    private const double CornerRadiusDip = 22;

    /// <summary>Not frozen: its viewbox follows the window while it moves.</summary>
    private readonly ImageBrush _backdropBrush = new()
    {
        ViewboxUnits = BrushMappingMode.Absolute,
        Stretch = Stretch.Fill,
    };

    private bool _isBackdropShown;

    private void InitializeGlass()
    {
        // The backdrop is a small blurred image: linear filtering is smooth enough and the cheapest to stretch.
        RenderOptions.SetBitmapScalingMode(_backdropBrush, BitmapScalingMode.Linear);
        GlassContent.SizeChanged += (_, e) =>
            GlassContent.Clip = new RectangleGeometry(new Rect(e.NewSize), CornerRadiusDip, CornerRadiusDip);
        LocationChanged += (_, _) => UpdateBackdropViewbox();
        SizeChanged += (_, _) => UpdateBackdropViewbox();

        _host.Glass.Changed += OnGlassChanged;
        Closed += (_, _) => _host.Glass.Changed -= OnGlassChanged;
    }

    private void OnGlassChanged(object? sender, EventArgs e) => ApplyGlassColors();

    /// <summary>
    /// Recomputes the colours for the wallpaper currently behind the fence. Called when the fence is shown, after a
    /// move or a resize, and when the wallpaper or the theme changes; moving only shifts the backdrop meanwhile.
    /// </summary>
    internal void ApplyGlassColors()
    {
        var glass = _host.Glass;
        var backdrop = glass.Backdrop;
        var colors = GlassPalette.Compute(glass.Theme, backdrop?.GetAverageColor(GetGlassBounds()), glass.TintColor, glass.Style.Opacity);

        _isBackdropShown = colors.IsBackdropVisible && backdrop is not null;
        _backdropBrush.ImageSource = _isBackdropShown ? backdrop!.Image : null;
        UpdateBackdropViewbox();
        GlassBrushes.Apply(Resources, colors, _isBackdropShown ? _backdropBrush : null);
    }

    private void UpdateBackdropViewbox()
    {
        if (_isBackdropShown && _host.Glass.Backdrop is { } backdrop)
        {
            _backdropBrush.Viewbox = backdrop.GetViewbox(GetGlassBounds());
        }
    }
}
