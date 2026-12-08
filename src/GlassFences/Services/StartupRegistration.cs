using Microsoft.Win32;

namespace GlassFences.Services;

/// <summary>
/// Launches the application when the user logs on, through a per-user "Run" entry (no administrator rights).
/// The entry is rewritten at every start so that it follows the portable executable when it is moved.
/// </summary>
internal sealed class StartupRegistration
{
    /// <summary>Name of the value, as shown in the "Startup apps" page of Windows.</summary>
    public const string ValueName = "GlassFences";

    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovedKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    private readonly RegistryKey _root;

    /// <param name="root">Registry root holding the entries; the current user's hive outside of tests.</param>
    public StartupRegistration(RegistryKey root)
    {
        _root = root;
    }

    /// <summary>Registration of the current user.</summary>
    public static StartupRegistration ForCurrentUser { get; } = new(Registry.CurrentUser);

    /// <summary>Returns the command Windows runs at logon.</summary>
    public static string BuildCommand(string executablePath) => $"\"{executablePath}\" --startup";

    /// <summary>True when an entry exists, whatever executable it points to.</summary>
    public bool IsRegistered()
    {
        using var key = _root.OpenSubKey(RunKeyPath);
        return key?.GetValue(ValueName) is string;
    }

    /// <summary>
    /// True when the entry was turned off from the Task Manager or the Settings app: Windows keeps the entry but
    /// skips it, and records that choice as an odd first byte (3 or 7) in its "StartupApproved" list.
    /// </summary>
    public bool IsDisabledByUser()
    {
        using var key = _root.OpenSubKey(ApprovedKeyPath);
        return key?.GetValue(ValueName) is byte[] { Length: > 0 } state && (state[0] & 1) != 0;
    }

    /// <summary>Creates or refreshes the entry for <paramref name="executablePath"/>.</summary>
    /// <param name="executablePath">Executable to launch at logon.</param>
    /// <param name="shouldOverrideUserChoice">
    /// True when the user just turned the option on in the application: a "disabled" mark left by the Task Manager
    /// is then removed, otherwise it is respected.
    /// </param>
    public void Register(string executablePath, bool shouldOverrideUserChoice)
    {
        string command = BuildCommand(executablePath);
        using (var key = _root.CreateSubKey(RunKeyPath))
        {
            if (key.GetValue(ValueName) as string != command)
            {
                key.SetValue(ValueName, command);
            }
        }

        if (shouldOverrideUserChoice)
        {
            using var approvedKey = _root.OpenSubKey(ApprovedKeyPath, writable: true);
            approvedKey?.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }

    /// <summary>Removes the entry if present.</summary>
    public void Unregister()
    {
        using var key = _root.OpenSubKey(RunKeyPath, writable: true);
        key?.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
