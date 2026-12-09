using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GlassFences.Glass;
using GlassFences.Models;
using GlassFences.Services;
using GlassFences.ViewModels;

namespace GlassFences.Views;

/// <summary>
/// Live preview: a sample fence drawn with the real glass over the wallpaper of the primary monitor. The card shows
/// the monitor scaled down; the sample fence uses the frosted backdrop of the matching part of the screen.
/// </summary>
internal partial class SettingsWindow
{
    private const double PreviewCornerRadius = 16;

    /// <summary>Wide enough for a sharp card on high DPI screens, small enough to decode quickly.</summary>
    private const int PreviewWallpaperDecodeWidth = 1280;

    private readonly ImageBrush _previewBackdropBrush = new()
    {
        ViewboxUnits = BrushMappingMode.Absolute,
        Stretch = Stretch.Fill,
    };

    private readonly List<(PreviewItemViewModel Item, string Path)> _sampleItems = new();
    private IIconLoader? _sampleIconLoader;
    private MonitorDescriptor? _previewMonitor;
    private WallpaperBackdrop? _previewedBackdrop;
    private bool _isPreviewWallpaperLoaded;

    private void InitializePreview(IIconLoader iconLoader)
    {
        RenderOptions.SetBitmapScalingMode(_previewBackdropBrush, BitmapScalingMode.Linear);
        var monitors = MonitorService.GetMonitors();
        _previewMonitor = monitors.Count > 0 ? monitors[0] : null;

        _sampleIconLoader = iconLoader;
        LoadSampleItems();
        ApplySampleIconSize();
        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SettingsViewModel.IconSize))
            {
                ApplySampleIconSize();
            }
        };

        PreviewCard.SizeChanged += (_, e) =>
        {
            PreviewCard.Clip = new RectangleGeometry(new Rect(e.NewSize), PreviewCornerRadius, PreviewCornerRadius);
            UpdatePreview();
        };

        // Bigger icons make a bigger sample fence, over another part of the wallpaper.
        SampleFence.SizeChanged += (_, _) => UpdatePreview();
    }

    /// <summary>Redraws the sample fence with the current glass; reloads the wallpaper when it changed.</summary>
    private void UpdatePreview()
    {
        var backdrop = _glass.Backdrop;
        if (!_isPreviewWallpaperLoaded || !ReferenceEquals(backdrop, _previewedBackdrop))
        {
            _isPreviewWallpaperLoaded = true;
            _previewedBackdrop = backdrop;
            LoadPreviewWallpaper();
        }

        var screenRect = GetSampleFenceScreenRect();
        var averageColor = screenRect is { } rect ? backdrop?.GetAverageColor(rect) : null;
        var colors = GlassPalette.Compute(_glass.Theme, averageColor, _glass.TintColor, _glass.Style.Opacity);

        bool isBackdropShown = colors.IsBackdropVisible && backdrop is not null && screenRect is not null;
        _previewBackdropBrush.ImageSource = isBackdropShown ? backdrop!.Image : null;
        if (isBackdropShown)
        {
            _previewBackdropBrush.Viewbox = backdrop!.GetViewbox(screenRect!.Value);
        }

        GlassBrushes.Apply(SampleFence.Resources, colors, isBackdropShown ? _previewBackdropBrush : null);
    }

    private void LoadPreviewWallpaper()
    {
        var info = WallpaperInfoReader.Read();
        var background = new SolidColorBrush(info.BackgroundColor);
        background.Freeze();
        PreviewCard.Background = background;
        PreviewWallpaper.Source = null;

        var wallpaper = info.Monitors.FirstOrDefault(monitor => monitor.Bounds == _previewMonitor?.Bounds) ?? info.Monitors.FirstOrDefault();
        if (wallpaper?.ImagePath is not { } path || !File.Exists(path))
        {
            return;
        }

        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(path);
            image.DecodePixelWidth = PreviewWallpaperDecodeWidth;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            image.EndInit();
            image.Freeze();
            PreviewWallpaper.Source = image;
            PreviewWallpaper.Stretch = info.Fit switch
            {
                WallpaperFit.Fit => Stretch.Uniform,
                WallpaperFit.Stretch => Stretch.Fill,
                _ => Stretch.UniformToFill,
            };
        }
        catch (Exception exception) when (exception is IOException or NotSupportedException or UnauthorizedAccessException)
        {
            ErrorLog.Write("Loading the wallpaper of the settings preview", exception);
        }
    }

    /// <summary>
    /// Returns the part of the primary monitor that the sample fence stands for, assuming the card shows the monitor
    /// the way a "fill" wallpaper does: scaled to cover the card and centred.
    /// </summary>
    private PixelRect? GetSampleFenceScreenRect()
    {
        if (_previewMonitor is not { } monitor
            || PreviewCard.ActualWidth <= 0 || PreviewCard.ActualHeight <= 0
            || SampleFence.ActualWidth <= 0 || SampleFence.ActualHeight <= 0)
        {
            return null;
        }

        var bounds = monitor.Bounds;
        double scale = Math.Max(PreviewCard.ActualWidth / bounds.Width, PreviewCard.ActualHeight / bounds.Height);
        double offsetX = (PreviewCard.ActualWidth - bounds.Width * scale) / 2;
        double offsetY = (PreviewCard.ActualHeight - bounds.Height * scale) / 2;
        var fence = SampleFence.TransformToAncestor(PreviewCard)
            .TransformBounds(new Rect(0, 0, SampleFence.ActualWidth, SampleFence.ActualHeight));

        return new PixelRect(
            bounds.X + (int)Math.Round((fence.X - offsetX) / scale),
            bounds.Y + (int)Math.Round((fence.Y - offsetY) / scale),
            (int)Math.Round(fence.Width / scale),
            (int)Math.Round(fence.Height / scale));
    }

    /// <summary>Fills the sample fence with the user's own library folders; their icons come from <see cref="ApplySampleIconSize" />.</summary>
    private void LoadSampleItems()
    {
        var folders = new (string Name, Environment.SpecialFolder Folder)[]
        {
            ("Documents", Environment.SpecialFolder.MyDocuments),
            ("Images", Environment.SpecialFolder.MyPictures),
            ("Musique", Environment.SpecialFolder.MyMusic),
            ("Vidéos", Environment.SpecialFolder.MyVideos),
        };

        foreach (var (name, folder) in folders)
        {
            string path = Environment.GetFolderPath(folder);
            if (Directory.Exists(path))
            {
                _sampleItems.Add((new PreviewItemViewModel(name), path));
            }
        }

        SampleItems.ItemsSource = _sampleItems.Select(sample => sample.Item).ToList();
    }

    /// <summary>Sizes the sample icons like the icons of the fences, and loads them sharp at that size.</summary>
    private void ApplySampleIconSize()
    {
        double size = _viewModel.IconSize;
        SampleFence.Resources["Preview.IconSize"] = size;
        SampleFence.Resources["Preview.ItemWidth"] = size + FenceViewModel.ItemPadding;

        int pixelSize = (int)Math.Round(size * (_previewMonitor?.DpiScale ?? 1));
        foreach (var (item, path) in _sampleItems)
        {
            // Keep the previous icon until the new one is ready, so that the preview does not flicker.
            _sampleIconLoader?.Request(path, pixelSize, icon => item.Icon = icon ?? item.Icon);
        }
    }
}
