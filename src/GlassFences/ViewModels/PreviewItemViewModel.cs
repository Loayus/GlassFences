using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GlassFences.ViewModels;

/// <summary>An item of the sample fence shown in the settings window.</summary>
internal sealed partial class PreviewItemViewModel : ObservableObject
{
    public PreviewItemViewModel(string name)
    {
        Name = name;
    }

    public string Name { get; }

    /// <summary>Icon, loaded in the background.</summary>
    [ObservableProperty]
    private ImageSource? _icon;
}
