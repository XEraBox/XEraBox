namespace XemuManager.Core.LibraryManager;

/// <summary>
/// Raises <see cref="Changed"/> when a game file is added, deleted or renamed in the
/// library, or when a folder appears or disappears (e.g. an external drive).
/// </summary>
public sealed class LibraryWatcher : IDisposable
{
    // One copy or delete causes many events, so we wait until things are quiet
    private static readonly TimeSpan QuietTime = TimeSpan.FromSeconds(1.5);
    // A backup for what no device event reports, such as a network folder coming back
    private static readonly TimeSpan DriveCheck = TimeSpan.FromSeconds(30);

    private readonly object _lock = new();
    private readonly List<FileSystemWatcher> _watchers = [];
    private readonly Timer _quiet;
    private readonly Timer _drives;
    // directory -> should its subfolders be watched too
    private Dictionary<string, bool> _targets = new(StringComparer.OrdinalIgnoreCase);
    private HashSet<string> _available = new(StringComparer.OrdinalIgnoreCase);

    public event Action? Changed;

    public LibraryWatcher()
    {
        _quiet = new Timer(_ => Changed?.Invoke());
        _drives = new Timer(_ => CheckDrives(), null, DriveCheck, DriveCheck);
    }

    /// <summary>Replaces what is being watched.</summary>
    public void Watch(IEnumerable<string> folders, IEnumerable<string> files)
    {
        var targets = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in files)
            if (Path.GetDirectoryName(file) is { Length: > 0 } parent)
                targets[parent] = false;
        foreach (var folder in folders)
            targets[folder] = true;

        lock (_lock)
        {
            _targets = targets;
            Restart();
        }
    }

    /// <summary>
    /// Looks whether a watched folder appeared or disappeared. Call it when a drive
    /// is plugged in or removed.
    /// </summary>
    public void CheckDrives()
    {
        lock (_lock)
        {
            if (_available.SetEquals(_targets.Keys.Where(Directory.Exists)))
                return;
            Restart();
        }

        Schedule();
    }

    private void Restart()
    {
        foreach (var watcher in _watchers)
            watcher.Dispose();
        _watchers.Clear();
        _available = new HashSet<string>(_targets.Keys.Where(Directory.Exists), StringComparer.OrdinalIgnoreCase);

        foreach (var directory in _available)
        {
            try
            {
                var watcher = new FileSystemWatcher(directory)
                {
                    IncludeSubdirectories = _targets[directory],
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName
                                   | NotifyFilters.Size | NotifyFilters.LastWrite,
                };
                watcher.Created += OnEvent;
                watcher.Deleted += OnEvent;
                watcher.Changed += OnEvent;
                watcher.Renamed += OnRenamed;
                watcher.Error += (_, _) => Schedule();
                watcher.EnableRaisingEvents = true;
                _watchers.Add(watcher);
            }
            catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
            {
                // A folder we can't watch still gets scanned with the refresh button
            }
        }
    }

    private void OnEvent(object sender, FileSystemEventArgs e)
    {
        if (Matters(e.FullPath))
            Schedule();
    }

    private void OnRenamed(object sender, RenamedEventArgs e)
    {
        if (Matters(e.FullPath) || Matters(e.OldFullPath))
            Schedule();
    }

    // Game files, and folders (which have no extension)
    private static bool Matters(string path) =>
        GameLibrary.IsGameFile(path) || !Path.HasExtension(path);

    // Restarts the countdown; Changed fires once, after the last event
    private void Schedule() => _quiet.Change(QuietTime, Timeout.InfiniteTimeSpan);

    public void Dispose()
    {
        _drives.Dispose();
        _quiet.Dispose();
        lock (_lock)
        {
            foreach (var watcher in _watchers)
                watcher.Dispose();
            _watchers.Clear();
        }
    }
}
