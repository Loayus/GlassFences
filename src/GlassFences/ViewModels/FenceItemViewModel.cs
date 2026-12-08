using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using GlassFences.Models;

namespace GlassFences.ViewModels;

/// <summary>One file or folder shown inside a fence.</summary>
internal sealed partial class FenceItemViewModel : ObservableObject
{
    [ObservableProperty]
    private string _displayName;

    [ObservableProperty]
    private ImageSource? _icon;

    [ObservableProperty]
    private bool _isSelected;

    public FenceItemViewModel(FolderEntry entry)
    {
        Entry = entry;
        _displayName = entry.DisplayName;
    }

    public FolderEntry Entry { get; private set; }

    public string FullPath => Entry.FullPath;

    public bool IsDirectory => Entry.IsDirectory;

    /// <summary>Refreshes the entry; returns true when the file content changed and its image must be reloaded.</summary>
    public bool Update(FolderEntry entry)
    {
        bool hasContentChanged = entry.LastWriteTime != Entry.LastWriteTime || entry.Size != Entry.Size;
        Entry = entry;
        DisplayName = entry.DisplayName;
        return hasContentChanged;
    }
}
