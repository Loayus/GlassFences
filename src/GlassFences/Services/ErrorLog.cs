using System.Diagnostics;

namespace GlassFences.Services;

/// <summary>Appends unexpected errors to <c>error.log</c> next to the configuration file.</summary>
internal static class ErrorLog
{
    private const long MaxLogSizeBytes = 512 * 1024;
    private static readonly object SyncRoot = new();
    private static string? _logFilePath;

    /// <summary>Sets the directory that receives the log file.</summary>
    public static void Initialize(string directory) => _logFilePath = Path.Combine(directory, "error.log");

    /// <summary>Writes an exception with some context; never throws.</summary>
    public static void Write(string context, Exception exception)
    {
        Debug.WriteLine($"{context}: {exception}");
        if (_logFilePath is null)
        {
            return;
        }

        try
        {
            lock (SyncRoot)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_logFilePath)!);
                var info = new FileInfo(_logFilePath);
                if (info.Exists && info.Length > MaxLogSizeBytes)
                {
                    File.Move(_logFilePath, _logFilePath + ".old", overwrite: true);
                }

                File.AppendAllText(_logFilePath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {context}{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}");
            }
        }
        catch (Exception logException) when (logException is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Could not write error log: {logException.Message}");
        }
    }
}
