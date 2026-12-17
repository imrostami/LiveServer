using LiveServer.Watch;

namespace LiveServer.Tests;

public class FileWatcherServiceTests
{
    private static string CreateRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "ls-watch-" + Guid.NewGuid());
        Directory.CreateDirectory(root);
        return root;
    }

    [Fact]
    public async Task DisposeAsync_Completes()
    {
        var root = CreateRoot();
        try
        {
            var service = new FileWatcherService(new WatchOptions { RootPath = root, DebounceMs = 20 });
            service.Start();
            await service.DisposeAsync();
            await service.DisposeAsync();
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task DisposeAsync_DuringDebounce_CompletesQuickly()
    {
        var root = CreateRoot();
        try
        {
            var service = new FileWatcherService(new WatchOptions { RootPath = root, DebounceMs = 5000 });
            service.Start();

            var enqueue = typeof(FileWatcherService).GetMethod(
                "Enqueue",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            enqueue!.Invoke(service, new object[] { Path.Combine(root, "a.html"), WatchChangeKind.Created });

            await Task.Delay(100);

            var started = DateTime.UtcNow;
            await service.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2));
            Assert.True((DateTime.UtcNow - started).TotalSeconds < 2);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task DisposeAsync_WithSubscriber_Completes()
    {
        var root = CreateRoot();
        try
        {
            var service = new FileWatcherService(new WatchOptions { RootPath = root, DebounceMs = 20 });
            var signaled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            service.Changed += _ => signaled.TrySetResult();
            service.Start();

            var enqueue = typeof(FileWatcherService).GetMethod(
                "Enqueue",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            enqueue!.Invoke(service, new object[] { Path.Combine(root, "a.html"), WatchChangeKind.Created });

            await signaled.Task.WaitAsync(TimeSpan.FromSeconds(5));

            await service.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task Dispose_Sync_Completes()
    {
        var root = CreateRoot();
        try
        {
            var service = new FileWatcherService(new WatchOptions { RootPath = root, DebounceMs = 20 });
            service.Start();
            service.Dispose();
            service.Dispose();
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}