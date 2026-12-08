using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using H.NotifyIcon;
using H.NotifyIcon.Core;

namespace GlassFences.Views;

/// <summary>
/// Icon of the notification area. A left or right click opens the menu (new fence, fences, hide all, settings,
/// quit); the menu is rebuilt each time so that it lists the current fences and state.
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly ITrayMenuHost _host;
    private readonly TaskbarIcon _taskbarIcon;
    private readonly Dispatcher _dispatcher;

    public TrayIcon(ITrayMenuHost host)
    {
        _host = host;
        _dispatcher = Dispatcher.CurrentDispatcher;
        _taskbarIcon = new TaskbarIcon
        {
            ToolTipText = "GlassFences",
            IconSource = new BitmapImage(new Uri("pack://application:,,,/Assets/GlassFences.ico")),
            ContextMenu = new ContextMenu(),
            MenuActivation = PopupActivationMode.LeftOrRightClick,
            NoLeftClickDelay = true,
        };
        _taskbarIcon.PreviewTrayContextMenuOpen += (_, _) => RebuildMenu(_taskbarIcon.ContextMenu);

        // Efficiency mode would lower the priority of the whole process and make the fence animations stutter.
        _taskbarIcon.ForceCreate(enablesEfficiencyMode: false);
    }

    public void Dispose() => _taskbarIcon.Dispose();

    private void RebuildMenu(ContextMenu menu)
    {
        menu.Items.Clear();
        menu.Items.Add(CreateItem("Nouvelle fence", _host.CreateFence));
        menu.Items.Add(CreateItem("Nouvelle fence depuis un dossier…", _host.CreateFenceFromFolder));
        menu.Items.Add(CreateFencesItem());
        menu.Items.Add(new Separator());

        var hideItem = CreateItem("Masquer tout", _host.ToggleDesktopHidden);
        hideItem.IsChecked = _host.IsDesktopHidden;
        hideItem.ToolTip = "Masque ou réaffiche les icônes du bureau et les fences";
        menu.Items.Add(hideItem);
        menu.Items.Add(new Separator());

        menu.Items.Add(CreateItem("Paramètres…", _host.ShowSettings));
        menu.Items.Add(CreateItem("Quitter GlassFences", _host.Exit));
    }

    /// <summary>Submenu listing the fences, each with its own actions.</summary>
    private MenuItem CreateFencesItem()
    {
        var fencesItem = new MenuItem { Header = "Fences" };
        var fences = _host.Fences.OrderBy(fence => fence.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
        if (fences.Count == 0)
        {
            fencesItem.Items.Add(new MenuItem { Header = "Aucune fence", IsEnabled = false });
            return fencesItem;
        }

        foreach (var fence in fences)
        {
            Guid fenceId = fence.Id;

            // Underscores would otherwise be read as access keys.
            var fenceItem = new MenuItem { Header = fence.Title.Replace("_", "__") };
            fenceItem.Items.Add(CreateItem("Renommer…", () => _host.RenameFence(fenceId)));
            fenceItem.Items.Add(CreateItem("Ouvrir le dossier", () => _host.OpenFenceFolder(fenceId)));
            fenceItem.Items.Add(new Separator());
            fenceItem.Items.Add(CreateItem("Supprimer la fence", () => _host.DeleteFence(fenceId)));
            fencesItem.Items.Add(fenceItem);
        }

        return fencesItem;
    }

    private MenuItem CreateItem(string header, Action action)
    {
        var item = new MenuItem { Header = header };

        // Run after the menu closed, so that a dialog opened by the action gets the focus.
        item.Click += (_, _) => _dispatcher.BeginInvoke(DispatcherPriority.Input, action);
        return item;
    }
}
