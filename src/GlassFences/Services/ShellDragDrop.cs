using System.Runtime.InteropServices;
using GlassFences.Interop;
using IComDataObject = System.Runtime.InteropServices.ComTypes.IDataObject;

namespace GlassFences.Services;

/// <summary>Starts a drag of fence items with the data object Explorer itself would use.</summary>
internal static class ShellDragDrop
{
    /// <summary>
    /// Runs the drag loop until the drop. The drop target performs the move or the copy; this side never deletes
    /// anything afterwards, whatever effect the target reports.
    /// </summary>
    public static void DoDragDrop(nint ownerHwnd, IReadOnlyList<string> paths)
    {
        using var selection = ShellItemSelection.Create(paths);
        if (selection is null)
        {
            return;
        }

        var dataObject = (IComDataObject)selection.GetUIObject(ownerHwnd, ShellIids.DataObject);
        try
        {
            Shell32.SHDoDragDrop(ownerHwnd, dataObject, 0,
                Shell32.DropEffectCopy | Shell32.DropEffectMove | Shell32.DropEffectLink, out _);
        }
        finally
        {
            Marshal.ReleaseComObject(dataObject);
        }
    }
}
