using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace GlassFences.Glass;

/// <summary>Reads the Windows light or dark theme, the "Transparency effects" setting and the high contrast state.</summary>
internal sealed class ThemeService
{
    private const string PersonalizeKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string DwmKeyPath = @"Software\Microsoft\Windows\DWM";

    /// <summary>The settings read during the last refresh.</summary>
    public GlassTheme Current { get; private set; } = Read();

    /// <summary>Raised when <see cref="Current"/> changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Reads the settings again and raises <see cref="Changed"/> if they differ.</summary>
    public void Refresh()
    {
        var theme = Read();
        if (theme == Current)
        {
            return;
        }

        Current = theme;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Reads the current settings; missing values mean the Windows defaults (light, transparent).</summary>
    public static GlassTheme Read()
    {
        using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKeyPath);
        bool isLight = key?.GetValue("AppsUseLightTheme") is not int useLightTheme || useLightTheme != 0;
        bool isTransparencyEnabled = key?.GetValue("EnableTransparency") is not int enableTransparency || enableTransparency != 0;
        return new GlassTheme(isLight, isTransparencyEnabled, SystemParameters.HighContrast, SystemColors.WindowColor, SystemColors.WindowTextColor)
        {
            AccentColor = ReadAccentColor(),
        };
    }

    /// <summary>Reads the accent colour that DWM stores as 0xAABBGGRR.</summary>
    private static Color ReadAccentColor()
    {
        using var key = Registry.CurrentUser.OpenSubKey(DwmKeyPath);
        if (key?.GetValue("AccentColor") is int value)
        {
            uint abgr = unchecked((uint)value);
            return Color.FromRgb((byte)(abgr & 0xFF), (byte)((abgr >> 8) & 0xFF), (byte)((abgr >> 16) & 0xFF));
        }

        return GlassTheme.DefaultAccentColor;
    }
}
