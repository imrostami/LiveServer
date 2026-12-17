using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LiveServer.Tests;

public class PortFallbackTests
{
    private static string FindCsproj()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "src", "LiveServer", "LiveServer.csproj")))
        {
            dir = dir.Parent;
        }
        if (dir == null) throw new Exception("csproj not found");
        return Path.Combine(dir.FullName, "src", "LiveServer", "LiveServer.csproj");
    }

    private static async Task<(Process Process, int ActualPort)> StartServerAsync(
        string root,
        int requestedPort,
        string extraArgs,
        TimeSpan timeout)
    {
        var csproj = FindCsproj();
        var exe = Path.Combine(Path.GetDirectoryName(csproj)!, "bin", "Debug", "net10.0", "liveserver.exe");
        var psi = new ProcessStartInfo
        {
            FileName = exe,
            Arguments = "\"" + root + "\" --port " + requestedPort + " --host 127.0.0.1 " + extraArgs,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        var process = Process.Start(psi)!;
        var output = new StringBuilder();
        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                lock (output) output.AppendLine(e.Data);
            }
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                lock (output) output.AppendLine(e.Data);
            }
        };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        var deadline = DateTime.UtcNow + timeout;
        var actualPort = 0;

        while (DateTime.UtcNow < deadline && !process.HasExited)
        {
            lock (output)
            {
                var match = Regex.Match(
                    output.ToString(),
                    @"Now listening on: https?://[^/\s]+:(\d+)");
                if (match.Success)
                {
                    actualPort = int.Parse(match.Groups[1].Value);
                }
            }

            if (actualPort > 0)
            {
                break;
            }

            await Task.Delay(250);
        }

        if (actualPort == 0)
        {
            try { process.Kill(entireProcessTree: true); } catch { }
            string details;
            lock (output) details = output.ToString();
            throw new Exception("Server did not start. " + details);
        }

        return (process, actualPort);
    }

    private static async Task<int> GetStatusPortAsync(int port)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        for (var attempt = 0; attempt < 10; attempt++)
        {
            try
            {
                var json = await http.GetStringAsync("http://127.0.0.1:" + port + "/__management/api/status");
                using var document = JsonDocument.Parse(json);
                return document.RootElement.GetProperty("port").GetInt32();
            }
            catch
            {
                await Task.Delay(500);
            }
        }

        throw new Exception("Status endpoint did not respond.");
    }

    [Fact]
    public async Task RequestedPort_Available_UsesRequestedPort()
    {
        var root = Path.Combine(Path.GetTempPath(), "ls-port-" + Guid.NewGuid());
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "index.html"), "<html><body>hi</body></html>");

        Process? process = null;
        try
        {
            var requestedPort = 21000 + Random.Shared.Next(0, 1000);
            (process, var actualPort) = await StartServerAsync(root, requestedPort, "--mode files", TimeSpan.FromSeconds(60));
            Assert.Equal(requestedPort, actualPort);

            var statusPort = await GetStatusPortAsync(actualPort);
            Assert.Equal(requestedPort, statusPort);
        }
        finally
        {
            process?.Kill(entireProcessTree: true);
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task RequestedPort_Occupied_FallsBackToEphemeralPort()
    {
        var root = Path.Combine(Path.GetTempPath(), "ls-portb-" + Guid.NewGuid());
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "index.html"), "<html><body>hi</body></html>");

        var requestedPort = 22000 + Random.Shared.Next(0, 1000);
        var listener = new TcpListener(IPAddress.Loopback, requestedPort);
        listener.Start();

        Process? process = null;
        try
        {
            (process, var actualPort) = await StartServerAsync(root, requestedPort, "--mode files", TimeSpan.FromSeconds(60));
            Assert.NotEqual(requestedPort, actualPort);
            await Task.Delay(1000);
            Assert.True(actualPort > 0);

            var statusPort = await GetStatusPortAsync(actualPort);
            Assert.Equal(actualPort, statusPort);
        }
        finally
        {
            listener.Stop();
            process?.Kill(entireProcessTree: true);
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task PortZero_AssignsEphemeralPort()
    {
        var root = Path.Combine(Path.GetTempPath(), "ls-port0-" + Guid.NewGuid());
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "index.html"), "<html><body>hi</body></html>");

        Process? process = null;
        try
        {
            (process, var actualPort) = await StartServerAsync(root, 0, "--mode files", TimeSpan.FromSeconds(60));
            Assert.True(actualPort > 0);

            var statusPort = await GetStatusPortAsync(actualPort);
            Assert.Equal(actualPort, statusPort);
        }
        finally
        {
            process?.Kill(entireProcessTree: true);
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task InvalidHost_DoesNotStart()
    {
        var root = Path.Combine(Path.GetTempPath(), "ls-badhost-" + Guid.NewGuid());
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "index.html"), "<html><body>hi</body></html>");

        var requestedPort = 23000 + Random.Shared.Next(0, 1000);
        var csproj = FindCsproj();
        var exe = Path.Combine(Path.GetDirectoryName(csproj)!, "bin", "Debug", "net10.0", "liveserver.exe");
        var psi = new ProcessStartInfo
        {
            FileName = exe,
            Arguments = "\"" + root + "\" --port " + requestedPort + " --host 192.0.2.1",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        var process = Process.Start(psi)!;
        var exited = false;
        for (var i = 0; i < 40; i++)
        {
            if (process.HasExited)
            {
                exited = true;
                break;
            }
            await Task.Delay(250);
        }

        if (!exited)
        {
            try { process.Kill(entireProcessTree: true); } catch { }
        }

        Assert.True(exited, "Server process did not exit for invalid host.");
        Assert.NotEqual(0, process.ExitCode);
        Directory.Delete(root, true);
    }
}