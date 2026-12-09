using System.Windows;
using System.Windows.Media.Animation;

namespace GlassFences.Glass;

/// <summary>
/// Easing that follows a damped spring: the value overshoots its target slightly, then settles. The curve is used as
/// is (<see cref="EasingMode.EaseIn"/>) and always ends exactly on the target.
/// </summary>
public sealed class SpringEase : EasingFunctionBase
{
    public static readonly DependencyProperty DampingRatioProperty = DependencyProperty.Register(
        nameof(DampingRatio), typeof(double), typeof(SpringEase), new PropertyMetadata(0.62));

    public static readonly DependencyProperty StiffnessProperty = DependencyProperty.Register(
        nameof(Stiffness), typeof(double), typeof(SpringEase), new PropertyMetadata(11.0));

    public SpringEase()
    {
        EasingMode = EasingMode.EaseIn;
    }

    /// <summary>1 settles without overshoot; lower values bounce more. Clamped to [0.05, 1].</summary>
    public double DampingRatio
    {
        get => (double)GetValue(DampingRatioProperty);
        set => SetValue(DampingRatioProperty, value);
    }

    /// <summary>Natural angular frequency of the spring, in radians per animation duration.</summary>
    public double Stiffness
    {
        get => (double)GetValue(StiffnessProperty);
        set => SetValue(StiffnessProperty, value);
    }

    /// <summary>Returns the eased progress for a linear progress between 0 and 1.</summary>
    internal double Evaluate(double progress)
    {
        if (progress <= 0)
        {
            return 0;
        }

        if (progress >= 1)
        {
            return 1;
        }

        // The spring has almost settled at the end of the animation; spreading the tiny remaining error over the
        // whole curve makes it end exactly on the target without a visible jump.
        double residual = 1 - Displacement(1);
        return Displacement(progress) + residual * progress;
    }

    protected override double EaseInCore(double normalizedTime) => Evaluate(normalizedTime);

    protected override Freezable CreateInstanceCore() => new SpringEase();

    /// <summary>Position of a spring released from 0 towards 1, at time <paramref name="time"/>.</summary>
    private double Displacement(double time)
    {
        double damping = Math.Clamp(DampingRatio, 0.05, 1);
        double frequency = Math.Max(0.1, Stiffness);
        double decay = Math.Exp(-damping * frequency * time);

        if (damping >= 1)
        {
            return 1 - decay * (1 + frequency * time);
        }

        double dampedFrequency = frequency * Math.Sqrt(1 - damping * damping);
        return 1 - decay * (Math.Cos(dampedFrequency * time)
            + damping * frequency / dampedFrequency * Math.Sin(dampedFrequency * time));
    }
}
