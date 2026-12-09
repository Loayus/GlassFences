using System.Runtime.InteropServices;

namespace GlassFences.Interop;

/// <summary>P/Invoke declarations for shlwapi.dll.</summary>
internal static class Shlwapi
{
    /// <summary>Compares two names the way Explorer does ("file2" before "file10").</summary>
    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    public static extern int StrCmpLogicalW(string first, string second);
}
