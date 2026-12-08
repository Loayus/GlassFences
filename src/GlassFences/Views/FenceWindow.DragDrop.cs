using System.Windows;
using System.Windows.Input;
using GlassFences.Services;

namespace GlassFences.Views;

/// <summary>Dragging items out of the fence and dropping files into it.</summary>
internal partial class FenceWindow
{
    private Point _pressPoint;

    private void OnItemsPreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (_pressedItem is null || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var position = e.GetPosition(this);
        if (Math.Abs(position.X - _pressPoint.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(position.Y - _pressPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        var paths = ViewModel.SelectedItems.Select(item => item.FullPath).ToList();
        ResetPressState();
        if (paths.Count > 0)
        {
            ShellDragDrop.DoDragDrop(Handle, paths);
        }
    }

    private void OnGlassDragOver(object sender, DragEventArgs e)
    {
        e.Effects = ResolveDropEffect(e, out _, out _);
        ViewModel.IsDropTarget = e.Effects != DragDropEffects.None;
        ExpandTemporarily();
        e.Handled = true;
    }

    private void OnGlassDragLeave(object sender, DragEventArgs e) => ViewModel.IsDropTarget = false;

    private void OnGlassDrop(object sender, DragEventArgs e)
    {
        ViewModel.IsDropTarget = false;
        var effect = ResolveDropEffect(e, out var sources, out string destination);
        var toTransfer = sources.Where(source => !DropEffectResolver.IsDirectChild(source, destination)).ToList();
        if (effect == DragDropEffects.None || toTransfer.Count == 0)
        {
            e.Effects = DragDropEffects.None;
            return;
        }

        _ = ShellFileOperations.TransferAsync(toTransfer, destination, effect == DragDropEffects.Move, Handle);

        // The move is done here by the shell engine: reporting "none" guarantees the source never deletes anything.
        e.Effects = effect == DragDropEffects.Move ? DragDropEffects.None : effect;
        e.Handled = true;
    }

    /// <summary>Drops land in the fence folder, or in a sub-folder when released over a folder item.</summary>
    private DragDropEffects ResolveDropEffect(DragEventArgs e, out IReadOnlyList<string> sources, out string destination)
    {
        sources = e.Data.GetData(DataFormats.FileDrop) as string[] ?? Array.Empty<string>();
        var targetItem = FindItem(e.OriginalSource);
        destination = targetItem is { IsDirectory: true } ? targetItem.FullPath : ViewModel.FolderPath;

        if (ViewModel.IsFolderMissing)
        {
            return DragDropEffects.None;
        }

        return DropEffectResolver.Resolve(
            sources,
            destination,
            e.KeyStates.HasFlag(DragDropKeyStates.ControlKey),
            e.KeyStates.HasFlag(DragDropKeyStates.ShiftKey),
            e.AllowedEffects);
    }
}
