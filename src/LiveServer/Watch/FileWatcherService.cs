using System.IO;
using System.Threading.Channels;

namespace LiveServer.Watch;

public enum WatchChangeKind
{
    Created,
    Changed,
    Deleted,
    Renamed
}

public sealed record WatchEvent(
    string RelativePath,
    WatchChangeKind Kind,
    DateTimeOffset Timestamp);

public sealed class FileWatcherService : IDisposable
{
    private readonly WatchOptions _options;
    private readonly string _root;
    private readonly HashSet<string> _ignoredDirs;
    private readonly List<string> _includePatterns;
    private readonly Channel<WatchEvent> _channel;
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _processor;
    private readonly Dictionary<string, DateTimeOffset> _lastEvent =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();
    private FileSystemWatcher? _watcher;
    private bool _disposed;

    public event Action<WatchEvent>? Changed;

    public FileWatcherService(WatchOptions options)
    {
        _options = options;
        _root = Path.GetFullPath(options.RootPath);

        _ignoredDirs = new HashSet<string>(
            SplitList(options.Ignore),
            StringComparer.OrdinalIgnoreCase);

        _includePatterns = SplitList(options.Include).ToList();

        _channel = Channel.CreateBounded<WatchEvent>(
            new BoundedChannelOptions(options.MaxQueue)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = false
            });

        _processor = Task.Run(ProcessLoopAsync);
    }

    public void Start()
    {
        if (_watcher is not null)
        {
            return;
        }

        var watcher = new FileSystemWatcher(_root)
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.FileName
                | NotifyFilters.DirectoryName
                | NotifyFilters.LastWrite
                | NotifyFilters.Size
                | NotifyFilters.CreationTime,
            InternalBufferSize = 65536
        };

        watcher.Created += (_, args) =>
            Enqueue(args.FullPath, WatchChangeKind.Created);
        watcher.Changed += (_, args) =>
            Enqueue(args.FullPath, WatchChangeKind.Changed);
        watcher.Deleted += (_, args) =>
            Enqueue(args.FullPath, WatchChangeKind.Deleted);
        watcher.Renamed += (_, args) =>
            Enqueue(args.FullPath, WatchChangeKind.Renamed);
        watcher.EnableRaisingEvents = true;

        _watcher = watcher;
    }

    private void Enqueue(string fullPath, WatchChangeKind kind)
    {
        if (_disposed)
        {
            return;
        }

        if (IsIgnored(fullPath) || !IsIncluded(fullPath))
        {
            return;
        }

        var relativePath = Path.GetRelativePath(_root, fullPath)
            .Replace('\\', '/');

        if (relativePath.StartsWith("..", StringComparison.Ordinal))
        {
            return;
        }

        if (IsWithinDebounceWindow(relativePath))
        {
            return;
        }

        _channel.Writer.TryWrite(
            new WatchEvent(relativePath, kind, DateTimeOffset.UtcNow));
    }

    private bool IsWithinDebounceWindow(string relativePath)
    {
        lock (_lock)
        {
            var now = DateTimeOffset.UtcNow;

            if (_lastEvent.TryGetValue(relativePath, out var last)
                && (now - last).TotalMilliseconds < _options.DebounceMs)
            {
                _lastEvent[relativePath] = now;
                return true;
            }

            _lastEvent[relativePath] = now;
            return false;
        }
    }

    private async Task ProcessLoopAsync()
    {
        var pending = new Dictionary<string, WatchEvent>(
            StringComparer.OrdinalIgnoreCase);

        while (await _channel.Reader.WaitToReadAsync(_cts.Token))
        {
            while (_channel.Reader.TryRead(out var watchEvent))
            {
                pending[watchEvent.RelativePath] = watchEvent;
            }

            await Task.Delay(_options.DebounceMs, _cts.Token);

            while (_channel.Reader.TryRead(out var watchEvent))
            {
                pending[watchEvent.RelativePath] = watchEvent;
            }

            foreach (var entry in pending)
            {
                Changed?.Invoke(entry.Value);
            }

            pending.Clear();
        }
    }

    private bool IsIgnored(string fullPath)
    {
        var relativePath = Path.GetRelativePath(_root, fullPath);
        var segments = relativePath.Split(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);

        foreach (var segment in segments)
        {
            if (_ignoredDirs.Contains(segment))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsIncluded(string fullPath)
    {
        if (Directory.Exists(fullPath))
        {
            return true;
        }

        var extension = Path.GetExtension(fullPath);
        var fileName = Path.GetFileName(fullPath);

        foreach (var pattern in _includePatterns)
        {
            if (pattern.StartsWith("*.", StringComparison.Ordinal))
            {
                var patternExtension = pattern[1..];

                if (extension.Equals(patternExtension, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            else if (pattern.Equals(fileName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        _watcher?.Dispose();

        _cts.Cancel();

        _processor.Wait(TimeSpan.FromSeconds(2));

        _cts.Dispose();
    }

    private static string[] SplitList(string value)
    {
        return value.Split(
            ',',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
