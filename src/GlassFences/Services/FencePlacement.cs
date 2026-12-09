using GlassFences.Models;

namespace GlassFences.Services;

/// <summary>
/// Places a new fence where a window, such as the settings, does not hide it: fences stay under every other window.
/// </summary>
internal static class FencePlacement
{
    /// <summary>
    /// Returns bounds of <paramref name="width"/> by <paramref name="height"/> pixels centred in the free strip of
    /// <paramref name="workArea"/> left or right of <paramref name="window"/>, whichever is wider, top-aligned with the
    /// window. Returns null when neither strip is wide enough.
    /// </summary>
    public static PixelRect? FindBeside(PixelRect window, PixelRect workArea, int width, int height)
    {
        int leftRoom = window.X - workArea.X;
        int rightRoom = workArea.Right - window.Right;
        int room = Math.Max(leftRoom, rightRoom);
        if (room < width)
        {
            return null;
        }

        int stripLeft = rightRoom >= leftRoom ? window.Right : workArea.X;
        int fittedHeight = Math.Min(height, workArea.Height);
        int top = Math.Clamp(window.Y, workArea.Y, workArea.Bottom - fittedHeight);
        return new PixelRect(stripLeft + (room - width) / 2, top, width, fittedHeight);
    }
}
