using LiveServer.Cli;
using LiveServer.Infrastructure;
using Microsoft.Extensions.Hosting;
using System.Threading;

namespace LiveServer.Watch;

public sealed class LiveReloadCoordinator : IHostedService, IAsyncDisposable, IDisposable
{
    private readonly FileWatcherService _watcher;
    private readonly LiveReloadHub _hub;
    private readonly CliOptions _options;
    private readonly ConsolePrinter _printer;
    private readonly CancellationTokenSource _cts = new();
    private readonly List<Task> _pendingBroadcasts = new();
    private readonly object _pendingLock = new();
    private int _disposeState;

    public LiveReloadCoordinator(
        FileWatcherService watcher,
        LiveReloadHub hub,
        CliOptions options,
        ConsolePrinter printer)
    {
        _watcher = watcher;
        _hub = hub;
        _options = options;
        _printer = printer;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _watcher.Changed += OnFileChanged;
        _watcher.Start();
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {

        _watcher.Changed -= OnFileChanged;
        _watcher.Stop();

        _hub.DisconnectAll();

        _cts.Cancel();

        Task[] pending;

        lock (_pendingLock)
        {
            pending = _pendingBroadcasts.ToArray();
            _pendingBroadcasts.Clear();
        }

        try
        {
            await Task.WhenAll(pending).WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
        }
    }

    private void OnFileChanged(WatchEvent watchEvent)
    {
        var task = HandleFileChangedAsync(watchEvent, _cts.Token);

        lock (_pendingLock)
        {
            _pendingBroadcasts.Add(task);
        }

        _ = task.ContinueWith(
            completed =>
            {
                lock (_pendingLock)
                {
                    _pendingBroadcasts.Remove(completed);
                }
            },
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    private async Task HandleFileChangedAsync(
        WatchEvent watchEvent,
        CancellationToken cancellationToken)
    {
        try
        {
            var kind = ReloadClassifier.Classify(watchEvent.RelativePath);
            var eventType = kind == "css" && _options.CssHotReload
                ? "css"
                : "reload";
            var payload = $$"""{"file":"{{watchEvent.RelativePath}}","kind":"{{kind}}","clients":{{_hub.ClientCount}}}""";

            await _hub.BroadcastAsync(eventType, payload, cancellationToken);

            _printer.WriteLine(
                "[WATCH] " + watchEvent.Kind + ": " + watchEvent.RelativePath);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposeState, 1) == 1)
        {
            return;
        }

        _hub.DisconnectAll();

        _cts.Cancel();

        Task[] pending;

        lock (_pendingLock)
        {
            pending = _pendingBroadcasts.ToArray();
            _pendingBroadcasts.Clear();
        }

        try
        {
            await Task.WhenAll(pending);
        }
        catch (OperationCanceledException)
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
}
