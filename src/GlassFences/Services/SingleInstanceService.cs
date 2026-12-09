using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using GlassFences.Interop;

namespace GlassFences.Services;

/// <summary>
/// Ensures a single running instance per configuration directory, and lets a second instance forward its
/// command (for example "new-fence" from the desktop context menu) to the first one.
/// </summary>
internal sealed class SingleInstanceService : IDisposable
{
    private readonly string _instanceId;
    private Mutex? _mutex;

    public SingleInstanceService(AppPaths paths)
    {
        _instanceId = paths.IsCustomConfigDirectory ? "GlassFences." + HashOf(paths.ConfigDirectory) : "GlassFences";
    }

    /// <summary>Title of the hidden message window, used by other instances to find this one.</summary>
    public string MessageWindowTitle => _instanceId + ".MessageWindow";

    /// <summary>Tries to become the primary instance. Returns false when another instance already runs.</summary>
    public bool TryAcquire()
    {
        var mutex = new Mutex(initiallyOwned: true, $@"Local\{_instanceId}.SingleInstance", out bool isNew);
        if (!isNew)
        {
            mutex.Dispose();
            return false;
        }

        _mutex = mutex;
        return true;
    }

    /// <summary>Sends <paramref name="command"/> to the primary instance. Returns false if it could not be reached.</summary>
    public bool ForwardCommand(string command)
    {
        nint target = User32.FindWindow(null, MessageWindowTitle);
        if (target == 0)
        {
            return false;
        }

        // This process was just started by a user action, so it may pass its foreground right on:
        // without it the primary instance could not focus, for example, the title editor of a new fence.
        User32.AllowSetForegroundWindow(User32.AsfwAny);

        nint buffer = Marshal.StringToHGlobalUni(command);
        try
        {
            var data = new CopyDataStruct
            {
                Data = 1,
                DataLength = command.Length * sizeof(char),
                DataPointer = buffer,
            };
            return User32.SendMessage(target, User32.WmCopyData, 0, ref data) != 0;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    public void Dispose()
    {
        if (_mutex is not null)
        {
            _mutex.ReleaseMutex();
            _mutex.Dispose();
            _mutex = null;
        }
    }

    private static string HashOf(string value)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(value.ToUpperInvariant()));
        return Convert.ToHexString(hash, 0, 6);
    }
}
