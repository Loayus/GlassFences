using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using GlassFences.Glass;

namespace GlassFences.Views;

/// <summary>Spring animations of the fence itself; item hover animations are declared in the XAML template.</summary>
internal partial class FenceWindow
{
    private static readonly TimeSpan OpenScaleDuration = TimeSpan.FromMilliseconds(520);
    private static readonly TimeSpan OpenFadeDuration = TimeSpan.FromMilliseconds(200);
    private const double OpenStartScale = 0.94;

    /// <summary>Makes the fence grow and fade in, unless Windows animations are turned off.</summary>
    private void PlayOpenAnimation()
    {
        if (!SystemParameters.ClientAreaAnimation)
        {
            return;
        }

        var scale = new ScaleTransform(OpenStartScale, OpenStartScale);
        ShadowMarginHost.RenderTransformOrigin = new Point(0.5, 0.5);
        ShadowMarginHost.RenderTransform = scale;

        var grow = new DoubleAnimation(OpenStartScale, 1, OpenScaleDuration) { EasingFunction = new SpringEase() };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);

        var fade = new DoubleAnimation(0, 1, OpenFadeDuration) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        ShadowMarginHost.BeginAnimation(OpacityProperty, fade);
    }
}
