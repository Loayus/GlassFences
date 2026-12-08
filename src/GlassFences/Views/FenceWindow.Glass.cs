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
        if (_isBackdropShown)
        {
            _backdropBrush.ImageSource = backdrop!.Image;
            UpdateBackdropViewbox();
            Resources["Glass.BaseBrush"] = _backdropBrush;
            Resources["Glass.FillBrush"] = CreateBrush(colors.Fill);
        }
        else
        {
            _backdropBrush.ImageSource = null;
            Resources["Glass.BaseBrush"] = CreateBrush(colors.Fill);
            Resources["Glass.FillBrush"] = Brushes.Transparent;
        }

        Resources["Glass.ForegroundBrush"] = CreateBrush(colors.Foreground);
        Resources["Glass.SecondaryForegroundBrush"] = CreateBrush(colors.SecondaryForeground);
        Resources["Glass.HoverBrush"] = CreateBrush(colors.Hover);
        Resources["Glass.SelectionBrush"] = CreateBrush(colors.Selection);
        Resources["Glass.SelectionBorderBrush"] = CreateBrush(Color.FromArgb(0x59, colors.Foreground.R, colors.Foreground.G, colors.Foreground.B));
        Resources["Glass.RimBrush"] = CreateRimBrush(colors);
        Resources["Glass.SpecularBrush"] = CreateSpecularBrush(colors.Specular);
    }

    private void UpdateBackdropViewbox()
    {
        if (_isBackdropShown && _host.Glass.Backdrop is { } backdrop)
        {
            _backdropBrush.Viewbox = backdrop.GetViewbox(GetGlassBounds());
        }
    }

    private static Brush CreateRimBrush(GlassColors colors)
    {
        var middle = Color.FromArgb(
            (byte)((colors.RimHighlight.A + colors.RimShade.A) / 2), colors.RimHighlight.R, colors.RimHighlight.G, colors.RimHighlight.B);
        var brush = new LinearGradientBrush(
            new GradientStopCollection
            {
                new(colors.RimHighlight, 0),
                new(middle, 0.35),
                new(colors.RimShade, 1),
            },
            new Point(0, 0),
            new Point(1, 1));
        brush.Freeze();
        return brush;
    }

    private static Brush CreateSpecularBrush(Color specular)
    {
        var brush = new LinearGradientBrush(
            new GradientStopCollection
            {
                new(specular, 0),
                new(Color.FromArgb((byte)(specular.A / 4), specular.R, specular.G, specular.B), 0.18),
                new(Color.FromArgb(0, specular.R, specular.G, specular.B), 0.5),
            },
            new Point(0, 0),
            new Point(0, 1));
        brush.Freeze();
        return brush;
    }

    private static Brush CreateBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
