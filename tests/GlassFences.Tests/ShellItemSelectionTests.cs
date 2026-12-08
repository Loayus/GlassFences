using System.Runtime.InteropServices;
using GlassFences.Interop;
using GlassFences.Services;

namespace GlassFences.Tests;

public sealed class ShellItemSelectionTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "GlassFencesTests", Guid.NewGuid().ToString("N"));

    public ShellItemSelectionTests()
    {
        Directory.CreateDirectory(_folder);
    }

    [Fact]
    public void Create_ReturnsNullWhenNothingCanBeResolved()
    {
        Assert.Null(ShellItemSelection.Create(new[] { Path.Combine(_folder, "missing.txt") }));
    }

    [Fact]
    public void GetUIObject_ProvidesTheExplorerContextMenuWithItsVerbs()
    {
        string first = CreateFile("first.txt");
        string second = CreateFile("second.txt");

        var verbs = RunOnStaThread(() =>
        {
            using var selection = ShellItemSelection.Create(new[] { first, second })!;
            var menu = (IContextMenu)selection.GetUIObject(0, ShellIids.ContextMenu);
            nint popup = User32.CreatePopupMenu();
            try
            {
                Assert.True(menu.QueryContextMenu(popup, 0, 1, 0x7FFF, 0x10 /* CMF_CANRENAME */) >= 0);
                return ReadVerbs(menu, popup);
            }
            finally
            {
                User32.DestroyMenu(popup);
                Marshal.ReleaseComObject(menu);
            }
        });

        Assert.Contains("rename", verbs, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("copy", verbs, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void GetUIObject_ProvidesADataObjectCarryingTheFilePaths()
    {
        string first = CreateFile("first.txt");
        string second = CreateFile("second.txt");

        var droppedPaths = RunOnStaThread(() =>
        {
            using var selection = ShellItemSelection.Create(new[] { first, second })!;
            object dataObject = selection.GetUIObject(0, ShellIids.DataObject);
            try
            {
                return (string[])new System.Windows.DataObject(dataObject).GetData(System.Windows.DataFormats.FileDrop);
            }
            finally
            {
                Marshal.ReleaseComObject(dataObject);
            }
        });

        Assert.Equal(new[] { first, second }, droppedPaths);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string CreateFile(string name)
    {
        string path = Path.Combine(_folder, name);
        File.WriteAllText(path, "x");
        return path;
    }

    private static List<string> ReadVerbs(IContextMenu menu, nint popup)
    {
        var verbs = new List<string>();
        nint buffer = Marshal.AllocHGlobal(512);
        try
        {
            for (int index = 0; index < GetMenuItemCount(popup); index++)
            {
                uint commandId = GetMenuItemID(popup, index);
                if (commandId is 0 or uint.MaxValue)
                {
                    continue;
                }

                Marshal.WriteInt16(buffer, 0);
                if (menu.GetCommandString(commandId - 1, 0x4 /* GCS_VERBW */, 0, buffer, 256) >= 0)
                {
                    verbs.Add(Marshal.PtrToStringUni(buffer) ?? string.Empty);
                }
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }

        return verbs;
    }

    private static T RunOnStaThread<T>(Func<T> action)
    {
        T result = default!;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        return failure is null ? result : throw new InvalidOperationException("STA action failed", failure);
    }

    [DllImport("user32.dll")]
    private static extern int GetMenuItemCount(nint menu);

    [DllImport("user32.dll")]
    private static extern uint GetMenuItemID(nint menu, int position);
}
