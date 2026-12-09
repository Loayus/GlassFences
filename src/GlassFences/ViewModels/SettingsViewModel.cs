using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GlassFences.Models;
using GlassFences.Services;

namespace GlassFences.ViewModels;

/// <summary>
/// State of the settings window. Every change is written to <see cref="AppSettings"/> at once and reported, so that
/// the application applies it immediately: there is no "OK" button, as in the Windows settings.
/// </summary>
internal sealed class SettingsViewModel : ObservableObject
{
    /// <summary>Lowest manual opacity, in percent: below it the tint is not visible any more.</summary>
    public const double MinimumOpacityPercent = 5;

    /// <summary>Highest manual opacity, in percent: above it the glass hardly lets the wallpaper through.</summary>
    public const double MaximumOpacityPercent = 85;

    /// <summary>Bounds of the icon size slider, in device independent pixels.</summary>
    public const double MinimumIconSize = AppSettings.MinimumIconSize;

    /// <inheritdoc cref="MinimumIconSize" />
    public const double MaximumIconSize = AppSettings.MaximumIconSize;

    private readonly AppSettings _settings;
    private readonly Action<SettingsArea> _onChanged;
    private readonly Func<bool> _isStartupDisabledByWindows;
    private readonly double _defaultOpacity;
    private double _opacityPercent;

    /// <param name="settings">Settings edited in place.</param>
    /// <param name="accentColor">Current Windows accent colour, shown on its swatch.</param>
    /// <param name="defaultOpacity">Opacity used by the current theme, proposed when the opacity becomes manual.</param>
    /// <param name="isStartupDisabledByWindows">Tells whether the logon entry was turned off in the Task Manager.</param>
    /// <param name="onChanged">Called after each change with the group of settings to apply.</param>
    /// <param name="createFence">Creates a new fence, from the button of the window.</param>
    public SettingsViewModel(
        AppSettings settings,
        Color accentColor,
        double defaultOpacity,
        Func<bool> isStartupDisabledByWindows,
        Action<SettingsArea> onChanged,
        Action createFence)
    {
        _settings = settings;
        _onChanged = onChanged;
        _isStartupDisabledByWindows = isStartupDisabledByWindows;
        _defaultOpacity = defaultOpacity;
        _opacityPercent = Math.Round((settings.GlassOpacity ?? defaultOpacity) * 100);
        Tints = TintOption.CreateOptions(accentColor, settings.GlassTint);
        IsStartupBlockedByWindows = settings.IsStartWithWindowsEnabled && isStartupDisabledByWindows();
        CreateFenceCommand = new RelayCommand(createFence);
    }

    /// <summary>Creates a new fence.</summary>
    public IRelayCommand CreateFenceCommand { get; }

    public bool IsStartWithWindowsEnabled
    {
        get => _settings.IsStartWithWindowsEnabled;
        set
        {
            if (SetProperty(_settings.IsStartWithWindowsEnabled, value, _settings, (settings, isEnabled) => settings.IsStartWithWindowsEnabled = isEnabled))
            {
                _onChanged(SettingsArea.Startup);
                IsStartupBlockedByWindows = value && _isStartupDisabledByWindows();
                OnPropertyChanged(nameof(IsStartupBlockedByWindows));
            }
        }
    }

    /// <summary>True when the option is on but Windows skips the entry (turned off in the Task Manager).</summary>
    public bool IsStartupBlockedByWindows { get; private set; }

    public bool IsDesktopMenuEnabled
    {
        get => _settings.IsDesktopMenuEnabled;
        set => Update(_settings.IsDesktopMenuEnabled, value, (settings, isEnabled) => settings.IsDesktopMenuEnabled = isEnabled, SettingsArea.DesktopMenu);
    }

    public bool IsDoubleClickHideEnabled
    {
        get => _settings.IsDoubleClickHideEnabled;
        set => Update(_settings.IsDoubleClickHideEnabled, value, (settings, isEnabled) => settings.IsDoubleClickHideEnabled = isEnabled, SettingsArea.DoubleClickHide);
    }

    public bool IsSnappingEnabled
    {
        get => _settings.IsSnappingEnabled;
        set => Update(_settings.IsSnappingEnabled, value, (settings, isEnabled) => settings.IsSnappingEnabled = isEnabled, SettingsArea.Snapping);
    }

    /// <summary>Grid step in device independent pixels; a double for the slider.</summary>
    public double GridSize
    {
        get => _settings.GridSize;
        set
        {
            if (Update(_settings.GridSize, (int)Math.Round(value), (settings, size) => settings.GridSize = size, SettingsArea.Snapping))
            {
                OnPropertyChanged(nameof(GridSizeText));
            }
        }
    }

    public string GridSizeText => $"{_settings.GridSize} px";

    public bool IsSystemAppearance
    {
        get => _settings.Appearance == AppearanceMode.System;
        set => SetAppearance(AppearanceMode.System, value);
    }

    public bool IsLightAppearance
    {
        get => _settings.Appearance == AppearanceMode.Light;
        set => SetAppearance(AppearanceMode.Light, value);
    }

    public bool IsDarkAppearance
    {
        get => _settings.Appearance == AppearanceMode.Dark;
        set => SetAppearance(AppearanceMode.Dark, value);
    }

    /// <summary>Tints offered as swatches.</summary>
    public IReadOnlyList<TintOption> Tints { get; }

    public TintOption? SelectedTint
    {
        get => TintOption.FindMatch(Tints, _settings.GlassTint);
        set
        {
            if (value is not null)
            {
                Update(_settings.GlassTint, value.Value, (settings, tint) => settings.GlassTint = tint, SettingsArea.Glass);
            }
        }
    }

    /// <summary>True when the opacity follows the theme and is raised automatically for readable text.</summary>
    public bool IsAutomaticOpacity
    {
        get => _settings.GlassOpacity is null;
        set
        {
            double? opacity = value ? null : _opacityPercent / 100;
            if (Update(_settings.GlassOpacity, opacity, (settings, newOpacity) => settings.GlassOpacity = newOpacity, SettingsArea.Glass))
            {
                if (value)
                {
                    // Show the value the glass is back to.
                    _opacityPercent = Math.Round(_defaultOpacity * 100);
                    OnPropertyChanged(nameof(OpacityPercent));
                    OnPropertyChanged(nameof(OpacityText));
                }

                OnPropertyChanged(nameof(IsManualOpacity));
            }
        }
    }

    public bool IsManualOpacity => !IsAutomaticOpacity;

    /// <summary>Manual opacity of the tint, in percent.</summary>
    public double OpacityPercent
    {
        get => _opacityPercent;
        set
        {
            double percent = Math.Round(Math.Clamp(value, MinimumOpacityPercent, MaximumOpacityPercent));
            if (!SetProperty(ref _opacityPercent, percent))
            {
                return;
            }

            OnPropertyChanged(nameof(OpacityText));
            if (!IsAutomaticOpacity)
            {
                Update(_settings.GlassOpacity, percent / 100, (settings, opacity) => settings.GlassOpacity = opacity, SettingsArea.Glass);
            }
        }
    }

    public string OpacityText => string.Create(CultureInfo.GetCultureInfo("fr-FR"), $"{_opacityPercent:0} %");

    /// <summary>Size of the icons in the fences, in device independent pixels; a double for the slider.</summary>
    public double IconSize
    {
        get => AppSettings.ClampIconSize(_settings.IconSize);
        set
        {
            int size = AppSettings.ClampIconSize((int)Math.Round(value));
            if (Update(_settings.IconSize, size, (settings, newSize) => settings.IconSize = newSize, SettingsArea.IconSize))
            {
                OnPropertyChanged(nameof(IconSizeText));
            }
        }
    }

    public string IconSizeText => $"{IconSize} px";

    /// <summary>Folder chosen for the folders of new fences, or null for the default one.</summary>
    public string? FencesRootFolder
    {
        get => _settings.FencesRootFolder;
        set
        {
            string? folder = string.IsNullOrWhiteSpace(value) ? null : value;
            if (Update(_settings.FencesRootFolder, folder, (settings, path) => settings.FencesRootFolder = path, SettingsArea.Folders))
            {
                OnPropertyChanged(nameof(FencesRootFolderText));
                OnPropertyChanged(nameof(HasCustomFencesRootFolder));
            }
        }
    }

    /// <summary>Folder actually used for the folders of new fences.</summary>
    public string FencesRootFolderText => _settings.FencesRootFolder ?? AppPaths.DefaultFencesRoot;

    public bool HasCustomFencesRootFolder => _settings.FencesRootFolder is not null;

    private void SetAppearance(AppearanceMode appearance, bool isSelected)
    {
        // Radio buttons also report the segment being unchecked; only the newly checked one counts.
        if (!isSelected || !Update(_settings.Appearance, appearance, (settings, mode) => settings.Appearance = mode, SettingsArea.Glass))
        {
            return;
        }

        OnPropertyChanged(nameof(IsSystemAppearance));
        OnPropertyChanged(nameof(IsLightAppearance));
        OnPropertyChanged(nameof(IsDarkAppearance));
    }

    /// <summary>Stores a new value, raises the change notification of the caller and reports the change.</summary>
    private bool Update<T>(T oldValue, T newValue, Action<AppSettings, T> store, SettingsArea area,
        [CallerMemberName] string? propertyName = null)
    {
        if (!SetProperty(oldValue, newValue, _settings, store, propertyName))
        {
            return false;
        }

        _onChanged(area);
        return true;
    }
}
