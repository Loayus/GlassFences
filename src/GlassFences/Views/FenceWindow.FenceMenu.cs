using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using GlassFences.Interop;
using GlassFences.Services;

namespace GlassFences.Views;

/// <summary>Fence menu (right-click on the title or on an empty area), title editing and paste.</summary>
internal partial class FenceWindow
{
    private const int DropEffectMove = 2;

    /// <summary>Starts editing the title in place.</summary>
    public void BeginTitleEdit()
    {
        TitleEditor.Text = ViewModel.Title;
        TitleText.Visibility = Visibility.Collapsed;
        TitleEditor.Visibility = Visibility.Visible;

        // Typing needs an active window; the fence goes back under the other windows once editing ends.
        Activate();
        TitleEditor.Focus();
        TitleEditor.SelectAll();
    }

    private void EndTitleEdit(bool isCommitted)
    {
        if (TitleEditor.Visibility != Visibility.Visible)
        {
            return;
        }

        TitleEditor.Visibility = Visibility.Collapsed;
        TitleText.Visibility = Visibility.Visible;
        string title = TitleEditor.Text.Trim();
        if (isCommitted && title.Length > 0 && title != ViewModel.Title)
        {
            _host.RenameFence(ViewModel.Id, title);
        }

        DesktopAttacher.SendToBottom(Handle);
    }

    private void OnTitleEditorKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Escape)
        {
            EndTitleEdit(isCommitted: e.Key == Key.Enter);
            e.Handled = true;
        }
    }

    private void OnTitleEditorLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) => EndTitleEdit(isCommitted: true);

    private void OnTitleBarMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        ShowFenceMenu();
        e.Handled = true;
    }

    private void ShowFenceMenu()
    {
        User32.GetCursorPos(out var cursor);
        bool hasFolder = !ViewModel.IsFolderMissing;

        var menu = new ContextMenu { PlacementTarget = this, Placement = PlacementMode.MousePoint };
        menu.Items.Add(CreateMenuItem("Renommer la fence", BeginTitleEdit));
        menu.Items.Add(CreateMenuItem(IsRolledUp ? "Dérouler la fence" : "Enrouler la fence", ToggleRollUp));
        var alwaysVisibleItem = CreateMenuItem("Toujours visible", () => _host.SetFenceAlwaysVisible(ViewModel.Id, !ViewModel.Config.IsAlwaysVisible));
        alwaysVisibleItem.IsChecked = ViewModel.Config.IsAlwaysVisible;
        alwaysVisibleItem.ToolTip = "Ne pas masquer cette fence lors d'un double-clic sur le bureau";
        menu.Items.Add(alwaysVisibleItem);
        menu.Items.Add(CreateMenuItem("Changer de dossier…", () => _host.ChangeFenceFolder(ViewModel.Id)));
        menu.Items.Add(CreateMenuItem("Ouvrir le dossier", () => ShellLauncher.Open(ViewModel.FolderPath, Handle), hasFolder));
        menu.Items.Add(CreateMenuItem("Coller", PasteFromClipboard, hasFolder && ContainsFiles()));
        menu.Items.Add(CreateMenuItem("Plus d'options (Explorateur)…",
            () => RunWithMenuOpen(() => _host.ShellMenu.ShowForFolderBackground(ViewModel.FolderPath, cursor)), hasFolder));
        menu.Items.Add(new Separator());
        menu.Items.Add(CreateMenuItem("Nouvelle fence", () => _host.CreateFence(cursor)));
        menu.Items.Add(CreateMenuItem("Nouvelle fence depuis un dossier…", () => _host.CreateFenceFromFolder(cursor)));
        menu.Items.Add(CreateMenuItem("Paramètres…", _host.ShowSettings));
        menu.Items.Add(new Separator());
        menu.Items.Add(CreateMenuItem("Supprimer la fence", () => _host.DeleteFence(ViewModel.Id)));
        TrackMenu(menu);
        menu.IsOpen = true;
    }

    private MenuItem CreateMenuItem(string header, Action action, bool isEnabled = true)
    {
        var item = new MenuItem { Header = header, IsEnabled = isEnabled };

        // Run after the menu closed, so it cannot steal the focus or the capture from what the action opens.
        item.Click += (_, _) => Dispatcher.BeginInvoke(DispatcherPriority.Input, action);
        return item;
    }

    private static bool ContainsFiles()
    {
        try
        {
            return Clipboard.ContainsFileDropList();
        }
        catch (COMException)
        {
            return false;
        }
    }

    /// <summary>Pastes files copied or cut in Explorer into the fence folder.</summary>
    private void PasteFromClipboard()
    {
        try
        {
            string folder = ViewModel.FolderPath;
            var files = Clipboard.GetFileDropList().Cast<string>()
                .Where(file => !DropEffectResolver.IsDirectChild(file, folder))
                .ToList();
            bool isCut = Clipboard.GetData("Preferred DropEffect") is MemoryStream { Length: >= 4 } stream
                && (BitConverter.ToInt32(stream.ToArray(), 0) & DropEffectMove) != 0;

            if (files.Count > 0)
            {
                _ = ShellFileOperations.TransferAsync(files, folder, isCut, Handle);
            }
        }
        catch (COMException exception)
        {
            ErrorLog.Write("Pasting files", exception);
        }
    }
}
