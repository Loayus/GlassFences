using GlassFences.Interop;

namespace GlassFences.Services;

/// <summary>
/// Moves, copies and renames files with the Explorer engine: progress window, conflict dialog ("Replace or skip")
/// and undo (Ctrl + Z in Explorer). Nothing is ever deleted or silently overwritten.
/// </summary>
internal static class ShellFileOperations
{
    private const uint FoRename = 0x0004;

    /// <summary>Renames <paramref name="path"/> to <paramref name="newName"/> within the same folder.</summary>
    public static Task RenameAsync(string path, string newName, nint ownerHwnd)
    {
        string folder = Path.GetDirectoryName(path) ?? string.Empty;
        var operation = new ShFileOpStruct
        {
            Hwnd = ownerHwnd,
            Function = FoRename,
            From = path + '\0',
            To = Path.Combine(folder, newName) + '\0',
            Flags = Shell32.FofAllowUndo,
        };
        return RunOnStaThreadAsync(operation);
    }

    // The shell shows its own progress and conflict dialogs; running on a separate thread keeps the fences responsive.
    private static Task RunOnStaThreadAsync(ShFileOpStruct operation)
    {
        var completion = new TaskCompletionSource();
        var thread = new Thread(() =>
        {
            try
            {
                int result = Shell32.SHFileOperation(ref operation);
                if (result != 0 && !operation.AnyOperationsAborted)
                {
                    ErrorLog.Write("Shell file operation", new IOException($"SHFileOperation failed with code 0x{result:X}."));
                }
            }
            finally
            {
                completion.SetResult();
            }
        })
        {
            IsBackground = false,
            Name = "GlassFences file operation",
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }
}
