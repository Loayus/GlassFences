using System.Windows;
using System.Windows.Media.Animation;
using GlassFences.Services;

namespace GlassFences.Views;

/// <summary>Fading out and in when the desktop is hidden or shown by a double click.</summary>
internal partial class FenceWindow
{
    private static readonly Duration FadeDuration = TimeSpan.FromMilliseconds(180);

    private bool _isHiddenByToggle;

    /// <summary>Fades the window out and hides it, or shows it and fades it in.</summary>
    internal void SetHiddenByToggle(bool isHidden)
    {
        if (isHidden == _isHiddenByToggle)
        {
            return;
        }

        _isHiddenByToggle = isHidden;
        bool isAnimated = IsVisible && SystemParameters.ClientAreaAnimation;

        if (!isHidden)
        {
            Show();
            DesktopAttacher.SendToBottom(Handle);
        }

        var fade = new DoubleAnimation(isHidden ? 0 : 1, isAnimated ? FadeDuration : TimeSpan.Zero)
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        if (isHidden)
        {
            // Hide only if no "show" request arrived while fading out.
            fade.Completed += (_, _) =>
            {
                if (_isHiddenByToggle)
                {
                    Hide();
                }
            };
        }

        BeginAnimation(OpacityProperty, fade);
    }
}
