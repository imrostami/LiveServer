using LiveServer.Cli;
using LiveServer.Infrastructure;
using Microsoft.Extensions.Hosting;

namespace LiveServer.Watch;

public sealed class LiveReloadCoordinator : IHostedService, IDisposable
{
    private readonly FileWatcherService _watcher;
    private readonly LiveReloadHub _hub;
    private readonly CliOptions _options;
    private readonly ConsolePrinter _printer;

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

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _watcher.Changed -= OnFileChanged;
        return Task.CompletedTask;
    }

    private async void OnFileChanged(WatchEvent watchEvent)
    {
        var kind = ReloadClassifier.Classify(watchEvent.RelativePath);
        var eventType = kind == "css" && _options.CssHotReload
            ? "css"
            : "reload";
        var payload = $$"""{"file":"{{watchEvent.RelativePath}}","kind":"{{kind}}","clients":{{_hub.ClientCount}}}""";

        await _hub.BroadcastAsync(eventType, payload, CancellationToken.None);

        _printer.WriteLine($"[WATCH] {watchEvent.Kind}: {watchEvent.RelativePath}");
    }

    public void Dispose()
    {
        _watcher.Changed -= OnFileChanged;
    }
}
