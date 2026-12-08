using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using GlassFences.Interop;
using GlassFences.Services;

namespace GlassFences.Views;

/// <summary>
/// Roll-up: a rolled fence shows only its title bar and unrolls while the mouse is over it. The window keeps its full
/// size; only the glass surface shrinks, and the fully transparent area below lets clicks through to the desktop.
/// </summary>
internal partial class FenceWindow
{
    private const double TitleBarHeightDip = 38;
    private static readonly Duration RollDuration = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan HoverExpandDelay = TimeSpan.FromMilliseconds(120);
    private static readonly TimeSpan HoverCollapseDelay = TimeSpan.FromMilliseconds(400);

    private DispatcherTimer? _hoverTimer;
    private bool _isExpanded = true;
    private int _openMenuCount;

    /// <summary>True when the fence is rolled up (it may still be temporarily unrolled by the mouse).</summary>
    private bool IsRolledUp => ViewModel.Config.IsRolledUp;

    private void InitializeRollUp()
    {
        _hoverTimer = new DispatcherTimer(DispatcherPriority.Input);
        _hoverTimer.Tick += (_, _) => UpdateHoverExpansion();
        MouseEnter += (_, _) => ScheduleHoverCheck(HoverExpandDelay);
        MouseLeave += (_, _) => ScheduleHoverCheck(HoverCollapseDelay);
        Closed += (_, _) => _hoverTimer.Stop();

        if (IsRolledUp)
        {
            SetExpanded(false, isAnimated: false);
        }
    }

    /// <summary>Rolls the fence up, or unrolls it for good.</summary>
    internal void ToggleRollUp()
    {
        bool isRolledUp = !IsRolledUp;
        _host.SetFenceRolledUp(ViewModel.Id, isRolledUp);

        // Rolling up from the title bar happens under the mouse: collapse at once instead of waiting for it to leave.
        SetExpanded(!isRolledUp, isAnimated: true);
    }

    /// <summary>Unrolls a rolled fence while something happens inside it (drag over, menu, title edit).</summary>
    private void ExpandTemporarily()
    {
        if (IsRolledUp && !_isExpanded)
        {
            SetExpanded(true, isAnimated: true);
        }

        ScheduleHoverCheck(HoverCollapseDelay);
    }

    /// <summary>Keeps the fence unrolled while one of its menus is open.</summary>
    private void TrackMenu(System.Windows.Controls.ContextMenu menu)
    {
        _openMenuCount++;
        menu.Closed += (_, _) =>
        {
            _openMenuCount--;
            ScheduleHoverCheck(HoverCollapseDelay);
        };
    }

    /// <summary>Shows a modal native menu while keeping the fence unrolled.</summary>
    private T RunWithMenuOpen<T>(Func<T> showMenu)
    {
        _openMenuCount++;
        try
        {
            return showMenu();
        }
        finally
        {
            _openMenuCount--;
            ScheduleHoverCheck(HoverCollapseDelay);
        }
    }

    private void RunWithMenuOpen(Action showMenu) => RunWithMenuOpen(() =>
    {
        showMenu();
        return true;
    });

    private void ScheduleHoverCheck(TimeSpan delay)
    {
        if (_hoverTimer is null || !IsRolledUp)
        {
            return;
        }

        _hoverTimer.Stop();
        _hoverTimer.Interval = delay;
        _hoverTimer.Start();
    }

    private void UpdateHoverExpansion()
    {
        _hoverTimer?.Stop();
        if (!IsRolledUp)
        {
            return;
        }

        bool shouldExpand = IsCursorOverSurface() || IsInteracting();
        if (shouldExpand != _isExpanded)
        {
            SetExpanded(shouldExpand, isAnimated: true);
        }

        // Keep watching while unrolled: leaving through a menu or a dialog does not always raise MouseLeave.
        if (shouldExpand)
        {
            ScheduleHoverCheck(HoverCollapseDelay);
        }
    }

    private bool IsInteracting() =>
        _openMenuCount > 0 || ViewModel.IsDropTarget || TitleEditor.IsVisible || _resizeEdges != ResizeEdges.None;

    /// <summary>Uses the real cursor position: WPF does not track the mouse reliably over a window that is never active.</summary>
    private bool IsCursorOverSurface()
    {
        if (!User32.GetCursorPos(out var cursor))
        {
            return false;
        }

        var bounds = GetGlassBounds();
        if (!_isExpanded)
        {
            bounds = bounds with { Height = (int)Math.Ceiling(TitleBarHeightDip * CurrentDpiScale) };
        }

        return bounds.Contains(cursor.X, cursor.Y);
    }

    private void SetExpanded(bool isExpanded, bool isAnimated)
    {
        _isExpanded = isExpanded;
        ResizeHandles.Visibility = isExpanded ? Visibility.Visible : Visibility.Collapsed;

        double fullHeight = Math.Max(TitleBarHeightDip, ActualHeight - 2 * ShadowMarginDip);
        double targetHeight = isExpanded ? fullHeight : TitleBarHeightDip;

        if (!isAnimated || !IsLoaded || !SystemParameters.ClientAreaAnimation)
        {
            ShadowMarginHost.BeginAnimation(HeightProperty, null);
            ApplySurfaceHeight(isExpanded, targetHeight);
            return;
        }

        double startHeight = ShadowMarginHost.ActualHeight;
        ShadowMarginHost.VerticalAlignment = VerticalAlignment.Top;
        var animation = new DoubleAnimation(startHeight, targetHeight, RollDuration)
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop,
        };
        animation.Completed += (_, _) =>
        {
            // A newer animation may have started meanwhile; only the latest one sets the final state.
            if (_isExpanded == isExpanded)
            {
                ApplySurfaceHeight(isExpanded, targetHeight);
            }
        };
        ShadowMarginHost.Height = targetHeight;
        ShadowMarginHost.BeginAnimation(HeightProperty, animation);
    }

    /// <summary>An unrolled surface follows the window size again; a rolled one keeps the title bar height.</summary>
    private void ApplySurfaceHeight(bool isExpanded, double rolledHeight)
    {
        if (isExpanded)
        {
            ShadowMarginHost.Height = double.NaN;
            ShadowMarginHost.VerticalAlignment = VerticalAlignment.Stretch;
        }
        else
        {
            ShadowMarginHost.Height = rolledHeight;
            ShadowMarginHost.VerticalAlignment = VerticalAlignment.Top;
        }
    }
}
