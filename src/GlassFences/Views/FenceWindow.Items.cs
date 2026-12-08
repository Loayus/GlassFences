using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using GlassFences.Interop;
using GlassFences.Services;
using GlassFences.ViewModels;

namespace GlassFences.Views;

/// <summary>Selection and activation of the items shown in the fence.</summary>
public partial class FenceWindow
{
    private FenceItemViewModel? _pressedItem;
    private bool _isSelectionDeferred;

    internal FenceViewModel? ViewModel => DataContext as FenceViewModel;

    private void OnItemsPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (ViewModel is not { } viewModel || IsInside<ScrollBar>(e.OriginalSource))
        {
            return;
        }

        var item = FindItem(e.OriginalSource);
        if (item is null)
        {
            viewModel.ClearSelection();
            return;
        }

        if (e.ClickCount == 2)
        {
            ShellLauncher.Open(item.FullPath, Handle);
            e.Handled = true;
            return;
        }

        // The window is never activated, so WPF does not track modifier keys: ask Windows directly.
        if (User32.IsKeyDown(User32.VkControl))
        {
            viewModel.ToggleSelection(item);
        }
        else if (User32.IsKeyDown(User32.VkShift))
        {
            viewModel.SelectRange(item);
        }
        else if (item.IsSelected)
        {
            // Keep a multiple selection intact in case this press starts a drag.
            _isSelectionDeferred = true;
        }
        else
        {
            viewModel.SelectOnly(item);
        }

        _pressedItem = item;
        e.Handled = true;
    }

    private void OnItemsPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_isSelectionDeferred && _pressedItem is not null)
        {
            ViewModel?.SelectOnly(_pressedItem);
        }

        ResetPressState();
    }

    private void ResetPressState()
    {
        _pressedItem = null;
        _isSelectionDeferred = false;
    }

    private void OnWindowDpiChanged(object sender, DpiChangedEventArgs e) => ViewModel?.SetDpiScale(e.NewDpi.DpiScaleX);

    /// <summary>Returns the item whose visual contains <paramref name="source"/>, if any.</summary>
    private static FenceItemViewModel? FindItem(object? source)
    {
        for (var current = source as DependencyObject; current is not null; current = GetParent(current))
        {
            if (current is FrameworkElement { DataContext: FenceItemViewModel item })
            {
                return item;
            }

            if (current is FenceWindow)
            {
                break;
            }
        }

        return null;
    }

    private static bool IsInside<T>(object? source)
        where T : DependencyObject
    {
        for (var current = source as DependencyObject; current is not null; current = GetParent(current))
        {
            if (current is T)
            {
                return true;
            }
        }

        return false;
    }

    private static DependencyObject? GetParent(DependencyObject element) =>
        element is Visual or System.Windows.Media.Media3D.Visual3D
            ? VisualTreeHelper.GetParent(element)
            : LogicalTreeHelper.GetParent(element);
}
