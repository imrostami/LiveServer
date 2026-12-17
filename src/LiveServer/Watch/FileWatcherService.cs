using System.IO;
using System.Threading;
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

public sealed class FileWatcherService : IAsyncDisposable, IDisposable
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
    private readonly object _disposeLock = new();
    private FileSystemWatcher? _watcher;
    private volatile bool _disposed;
    private int _disposeState;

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

        _processor = Task.Run(ProcessLoopAsync, _cts.Token);
    }

    public void Start()
    {
        if (_watcher is not null || _disposed)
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

    public void Stop()
    {
        if (_watcher is null)
        {
            return;
        }

        try
        {
            _watcher.EnableRaisingEvents = false;
        }
        catch (ObjectDisposedException)
        {
        }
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

        try
        {
            while (await _channel.Reader.WaitToReadAsync(_cts.Token))
            {
                DrainPending(pending);

                await Task.Delay(_options.DebounceMs, _cts.Token);

                DrainPending(pending);

                foreach (var entry in pending.Values.ToArray())
                {
                    try
                    {
                        Changed?.Invoke(entry);
                    }
                    catch
                    {
                    }
                }

                pending.Clear();
            }
        }
        catch (OperationCanceledException)
        when (_cts.IsCancellationRequested)
        {
        }
        catch (ChannelClosedException)
        {
        }
    }

    private void DrainPending(Dictionary<string, WatchEvent> pending)
    {
        while (_channel.Reader.TryRead(out var watchEvent))
        {
            pending[watchEvent.RelativePath] = watchEvent;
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

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposeState, 1) == 1)
        {
            return;
        }

        lock (_disposeLock)
        {
            _disposed = true;
        }

        if (_watcher is not null)
        {
            try
            {
                _watcher.EnableRaisingEvents = false;
            }
            catch (ObjectDisposedException)
            {
            }

            _watcher.Dispose();
            _watcher = null;
        }

        _channel.Writer.TryComplete();

        _cts.Cancel();

        try
        {
            await _processor.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        when (_cts.IsCancellationRequested)
        {
        }
        catch (Exception)
        {
        }

        _cts.Dispose();
    }

    public void Dispose()
    {
        DisposeAsync().AsTask().GetAwaiter().GetResult();
    }

    private static string[] SplitList(string value)
    {
        return value.Split(
            ',',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}