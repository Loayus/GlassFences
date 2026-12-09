namespace GlassFences.Services;

/// <summary>Hides or shows the desktop icons and the fences together (fences marked "always visible" stay).</summary>
internal sealed class DesktopVisibilityController
{
    private readonly FenceManager _fenceManager;
    private readonly bool _canChangeDesktopIcons;

    /// <param name="fenceManager">Fences to hide and show.</param>
    /// <param name="canChangeDesktopIcons">
    /// False for test instances (custom configuration folder), which only hide their own fences and leave the real
    /// desktop icons alone.
    /// </param>
    public DesktopVisibilityController(FenceManager fenceManager, bool canChangeDesktopIcons)
    {
        _fenceManager = fenceManager;
        _canChangeDesktopIcons = canChangeDesktopIcons;
    }

    /// <summary>True while the icons and fences are hidden.</summary>
    public bool IsHidden { get; private set; }

    /// <summary>Raised when <see cref="IsHidden"/> changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Hides everything when visible, shows everything when hidden.</summary>
    public void Toggle() => SetHidden(!IsHidden);

    public void SetHidden(bool isHidden)
    {
        if (isHidden == IsHidden)
        {
            return;
        }

        IsHidden = isHidden;
        if (_canChangeDesktopIcons)
        {
            DesktopIcons.SetVisible(!isHidden);
        }

        _fenceManager.SetFencesHidden(isHidden);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>A restarted Explorer creates visible icons: hide them again if needed.</summary>
    public void ReapplyAfterShellRestart()
    {
        if (IsHidden && _canChangeDesktopIcons)
        {
            DesktopIcons.SetVisible(false);
        }
    }

    /// <summary>Shows the icons again before the application exits.</summary>
    public void RestoreIcons()
    {
        if (IsHidden && _canChangeDesktopIcons)
        {
            DesktopIcons.SetVisible(true);
        }
    }
}
