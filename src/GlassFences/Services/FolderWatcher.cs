using System.Windows.Threading;

namespace GlassFences.Services;

/// <summary>
/// Watches one folder (not its sub-folders) and raises a single, debounced <see cref="Changed"/> event on the
/// UI thread after a burst of file system notifications.
/// </summary>
internal sealed class FolderWatcher : IDisposable
{
    private static readonly TimeSpan DebounceDelay = TimeSpan.FromMilliseconds(150);

    private readonly FileSystemWatcher _watcher;
    private readonly DispatcherTimer _debounceTimer;

    public FolderWatcher(string folderPath, Dispatcher dispatcher)
    {
        _debounceTimer = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = DebounceDelay };
        _debounceTimer.Tick += OnDebounceElapsed;

        _watcher = new FileSystemWatcher(folderPath)
        {
            IncludeSubdirectories = false,
            InternalBufferSize = 64 * 1024,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite
                | NotifyFilters.Size | NotifyFilters.Attributes,
        };
        _watcher.Created += OnFileSystemEvent;
        _watcher.Deleted += OnFileSystemEvent;
        _watcher.Changed += OnFileSystemEvent;
        _watcher.Renamed += OnFileSystemEvent;

        // Buffer overflow or folder deleted: a full reload resynchronizes everything.
        _watcher.Error += OnFileSystemEvent;
        _watcher.EnableRaisingEvents = true;
    }

    /// <summary>Raised on the UI thread once the folder content settled.</summary>
    public event EventHandler? Changed;

    public void Dispose()
    {
        _watcher.EnableRaisingEvents = false;
        _watcher.Dispose();
        _debounceTimer.Stop();
    }

    private void OnFileSystemEvent(object sender, EventArgs e)
    {
        _debounceTimer.Dispatcher.BeginInvoke(() =>
        {
            _debounceTimer.Stop();
            _debounceTimer.Start();
        });
    }

    private void OnDebounceElapsed(object? sender, EventArgs e)
    {
        _debounceTimer.Stop();
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
