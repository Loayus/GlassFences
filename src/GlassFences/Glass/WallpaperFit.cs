namespace GlassFences.Glass;

/// <summary>How the wallpaper image is placed on a monitor; the values match the Windows DESKTOP_WALLPAPER_POSITION.</summary>
internal enum WallpaperFit
{
    Center = 0,
    Tile = 1,
    Stretch = 2,
    Fit = 3,
    Fill = 4,
    Span = 5,
}
