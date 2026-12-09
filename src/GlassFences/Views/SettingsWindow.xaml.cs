using System.Reflection;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GlassFences.Glass;
using GlassFences.Services;
using GlassFences.ViewModels;
using Microsoft.Win32;

namespace GlassFences.Views;

/// <summary>
/// Settings window: a glass panel with rounded sections, iOS style switches and a live preview of the glass.
/// Changes apply as soon as they are made.
/// </summary>
internal partial class SettingsWindow : Window
{
    private const int HeaderIconPixelSize = 64;

    private readonly SettingsViewModel _viewModel;
    private readonly GlassEnvironment _glass;
    private readonly string _configDirectory;

    /// <param name="viewModel">Settings being edited.</param>
    /// <param name="glass">Glass environment, for the backdrop of the window and the preview.</param>
    /// <param name="iconLoader">Loads the icons of the sample fence.</param>
    /// <param name="configDirectory">Folder of <c>config.json</c>, opened from the "À propos" section.</param>
    public SettingsWindow(SettingsViewModel viewModel, GlassEnvironment glass, IIconLoader iconLoader, string configDirectory)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _glass = glass;
        _configDirectory = configDirectory;
        DataContext = viewModel;

        HeaderIcon.Source = LoadIconFrame(HeaderIconPixelSize);
        RenderOptions.SetBitmapScalingMode(HeaderIcon, BitmapScalingMode.HighQuality);
        VersionText.Text = $"GlassFences {Assembly.GetExecutingAssembly().GetName().Version?.ToString(3)}";

        SourceInitialized += (_, _) => ApplyBackdrop();
        _glass.Changed += OnGlassChanged;
        Closed += (_, _) => _glass.Changed -= OnGlassChanged;
        InitializePreview(iconLoader);
    }

    private nint Handle => new WindowInteropHelper(this).Handle;

    private void OnGlassChanged(object? sender, EventArgs e)
    {
        // The light or dark choice and the Windows settings also drive the title bar and the acrylic backdrop.
        ApplyBackdrop();
        UpdatePreview();
    }

    private void ApplyBackdrop()
    {
        if (!WindowBackdrop.TryApply(this, _glass.Theme))
        {
            // Transparency effects off, Windows 10 or high contrast: opaque window.
            SetResourceReference(BackgroundProperty, "Theme.WindowBrush");
        }
    }

    private static BitmapSource? LoadIconFrame(int pixelSize)
    {
        var decoder = BitmapDecoder.Create(
            new Uri("pack://application:,,,/Assets/GlassFences.ico"), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        return decoder.Frames.MinBy(frame => Math.Abs(frame.PixelWidth - pixelSize));
    }

    private void OnChangeFencesRootFolderClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Dossier des nouvelles fences", Multiselect = false };
        if (Directory.Exists(_viewModel.FencesRootFolderText))
        {
            dialog.InitialDirectory = _viewModel.FencesRootFolderText;
        }

        if (dialog.ShowDialog(this) == true)
        {
            _viewModel.FencesRootFolder = dialog.FolderName;
        }
    }

    private void OnResetFencesRootFolderClick(object sender, RoutedEventArgs e) => _viewModel.FencesRootFolder = null;

    private void OnOpenConfigFolderClick(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(_configDirectory);
        ShellLauncher.Open(_configDirectory, Handle);
    }
}
