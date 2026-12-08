using System.Windows;
using GlassFences.Glass;
using GlassFences.Interop;

namespace GlassFences.Views;

/// <summary>Small modal dialog asking for one line of text (for example a new file name).</summary>
public partial class TextInputDialog : Window
{
    private readonly Func<string, string?> _validate;

    /// <param name="title">Window title.</param>
    /// <param name="prompt">Explanation shown above the text box.</param>
    /// <param name="initialText">Pre-filled value, fully selected.</param>
    /// <param name="confirmText">Label of the confirmation button.</param>
    /// <param name="validate">Returns an error message for an invalid value, or null when it is acceptable.</param>
    public TextInputDialog(string title, string prompt, string initialText, string confirmText, Func<string, string?> validate)
    {
        InitializeComponent();
        _validate = validate;
        Title = title;
        PromptText.Text = prompt;
        InputBox.Text = initialText;
        ConfirmButton.Content = confirmText;
        SourceInitialized += (_, _) => WindowBackdrop.TryApply(this, ThemeResources.GetCurrent(Application.Current.Resources));
        Loaded += (_, _) =>
        {
            Activate();
            InputBox.Focus();
            InputBox.SelectAll();
        };
    }

    /// <summary>The confirmed value (only meaningful when <see cref="Window.ShowDialog"/> returned true).</summary>
    public string Value => InputBox.Text.Trim();

    /// <summary>Opens the dialog next to the mouse cursor and returns the value, or null when cancelled.</summary>
    public string? ShowNearCursor()
    {
        User32.GetCursorPos(out var cursor);
        var monitor = Services.MonitorService.GetMonitorForPoint(cursor.X, cursor.Y);
        Left = cursor.X / monitor.DpiScale - 40;
        Top = cursor.Y / monitor.DpiScale - 20;

        // Opened from the notification area or a screen edge, the dialog would extend past the work area.
        Loaded += (_, _) => KeepInside(monitor.WorkArea, monitor.DpiScale);
        return ShowDialog() == true ? Value : null;
    }

    private void KeepInside(Models.PixelRect workArea, double dpiScale)
    {
        double right = workArea.Right / dpiScale - ActualWidth;
        double bottom = workArea.Bottom / dpiScale - ActualHeight;
        Left = Math.Max(workArea.X / dpiScale, Math.Min(Left, right));
        Top = Math.Max(workArea.Y / dpiScale, Math.Min(Top, bottom));
    }

    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        string? error = _validate(Value);
        if (error is not null)
        {
            ErrorText.Text = error;
            ErrorText.Visibility = Visibility.Visible;
            return;
        }

        DialogResult = true;
    }
}
