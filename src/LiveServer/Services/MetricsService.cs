using System.Diagnostics;
using LiveServer.Hosting;

namespace LiveServer.Services;

public sealed class MetricsService : IDisposable
{
    private readonly Process _process = Process.GetCurrentProcess();
    private readonly object _gate = new();
    private long _totalDownloaded;
    private long _totalUploaded;
    private TimeSpan _lastCpuTime;
    private long _lastTimestamp = Stopwatch.GetTimestamp();
    private long _lastDownloaded;
    private long _lastUploaded;

    public MetricsService()
    {
        _lastCpuTime = _process.TotalProcessorTime;
    }

    public void AddDownload(long bytes)
    {
        if (bytes > 0)
        {
            Interlocked.Add(ref _totalDownloaded, bytes);
        }
    }

    public void AddUpload(long bytes)
    {
        if (bytes > 0)
        {
            Interlocked.Add(ref _totalUploaded, bytes);
        }
    }

    public MetricsSampleDto Sample()
    {
        lock (_gate)
        {
            _process.Refresh();

            var now = Stopwatch.GetTimestamp();
            var cpuTime = _process.TotalProcessorTime;
            var downloaded = Interlocked.Read(ref _totalDownloaded);
            var uploaded = Interlocked.Read(ref _totalUploaded);

            var elapsed = Stopwatch.GetElapsedTime(_lastTimestamp, now).TotalSeconds;
            if (elapsed <= 0)
            {
                elapsed = 1;
            }

            var cpuSeconds = (cpuTime - _lastCpuTime).TotalSeconds;
            var cpuPercent = Math.Clamp(
                cpuSeconds / elapsed / Math.Max(1, Environment.ProcessorCount) * 100,
                0,
                100);
            var downloadBps = Math.Max(0, downloaded - _lastDownloaded) / elapsed;
            var uploadBps = Math.Max(0, uploaded - _lastUploaded) / elapsed;

            _lastTimestamp = now;
            _lastCpuTime = cpuTime;
            _lastDownloaded = downloaded;
            _lastUploaded = uploaded;

            var memoryMb = Math.Round(
                _process.WorkingSet64 / (1024.0 * 1024.0),
                1);

            return new MetricsSampleDto(
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Math.Round(cpuPercent, 1),
                memoryMb,
                Math.Round(downloadBps),
                Math.Round(uploadBps));
        }
    }

    public void Dispose()
    {
        _process.Dispose();
    }
}
