using System.Runtime.InteropServices;
using GlassFences.Interop;

namespace GlassFences.Services;

/// <summary>
/// Shell identifiers (PIDLs) of items that share the same parent folder, as needed to ask the shell for their
/// context menu or their drag and drop data object. Frees every native resource on dispose.
/// </summary>
internal sealed class ShellItemSelection : IDisposable
{
    private readonly List<nint> _absolutePidls;
    private readonly IShellFolder _parentFolder;
    private readonly nint[] _childPidls;

    private ShellItemSelection(List<nint> absolutePidls, IShellFolder parentFolder, nint[] childPidls)
    {
        _absolutePidls = absolutePidls;
        _parentFolder = parentFolder;
        _childPidls = childPidls;
    }

    /// <summary>Resolves <paramref name="paths"/> (all in the same folder). Returns null when none can be resolved.</summary>
    public static ShellItemSelection? Create(IReadOnlyList<string> paths)
    {
        var absolutePidls = new List<nint>();
        var childPidls = new List<nint>();
        IShellFolder? parentFolder = null;

        foreach (string path in paths)
        {
            if (Shell32.SHParseDisplayName(path, 0, out nint pidl, 0, out _) != 0)
            {
                continue;
            }

            absolutePidls.Add(pidl);

            // The child PIDL points inside the absolute one, so it is freed with it.
            if (Shell32.SHBindToParent(pidl, ShellIids.ShellFolder, out object folder, out nint childPidl) != 0)
            {
                continue;
            }

            if (parentFolder is null)
            {
                parentFolder = (IShellFolder)folder;
            }
            else
            {
                Marshal.ReleaseComObject(folder);
            }

            childPidls.Add(childPidl);
        }

        if (parentFolder is null || childPidls.Count == 0)
        {
            absolutePidls.ForEach(Shell32.ILFree);
            return null;
        }

        return new ShellItemSelection(absolutePidls, parentFolder, childPidls.ToArray());
    }

    /// <summary>Asks the parent folder for a UI object (context menu, data object...) covering every item.</summary>
    public object GetUIObject(nint ownerHwnd, Guid interfaceId)
    {
        _parentFolder.GetUIObjectOf(ownerHwnd, (uint)_childPidls.Length, _childPidls, ref interfaceId, 0, out object result);
        return result;
    }

    public void Dispose()
    {
        Marshal.ReleaseComObject(_parentFolder);
        _absolutePidls.ForEach(Shell32.ILFree);
        _absolutePidls.Clear();
    }
}
