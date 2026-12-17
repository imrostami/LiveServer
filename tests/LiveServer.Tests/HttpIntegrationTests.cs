using System.Diagnostics;
using System.Net;
using System.Text.Json;

namespace LiveServer.Tests;

public class HttpIntegrationTests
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

    private static (Process proc, int port) StartServer(string root, string extraArgs)
    {
        var port = 19000 + Random.Shared.Next(0, 1000);
        var csproj = FindCsproj();
        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = "run --project \"" + csproj + "\" -- \"" + root + "\" --port " + port + " --host 127.0.0.1 " + extraArgs,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        var process = Process.Start(psi)!;
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        for (var attempt = 0; attempt < 120; attempt++)
        {
            try
            {
                http.GetAsync("http://127.0.0.1:" + port + "/").GetAwaiter().GetResult();
                return (process, port);
            }
            catch
            {
                if (process.HasExited)
                {
                    process.WaitForExit();
                    var error = process.StandardError.ReadToEnd();
                    var output = process.StandardOutput.ReadToEnd();
                    throw new Exception("Server exited before start. " + error + output);
                }
                Thread.Sleep(500);
            }
        }
        process.Kill(entireProcessTree: true);
        throw new Exception("Server did not start");
    }

    [Fact]
    public async Task StaticMode_ServesIndexAndHasNoDashboard()
    {
        var root = Path.Combine(Path.GetTempPath(), "ls-http-" + Guid.NewGuid());
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "index.html"), "<html><body>hi</body></html>");

        Process? process = null;
        try
        {
            (process, var port) = StartServer(root, "");
            var baseUrl = "http://127.0.0.1:" + port;
            using var noRedirect = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false });

            var index = await noRedirect.GetAsync(baseUrl + "/");
            Assert.Equal(HttpStatusCode.OK, index.StatusCode);
            Assert.Contains("hi", await index.Content.ReadAsStringAsync());

            var dashboard = await noRedirect.GetAsync(baseUrl + "/__management/");
            Assert.Equal(HttpStatusCode.NotFound, dashboard.StatusCode);

            var oldManagement = await noRedirect.GetAsync(baseUrl + "/__liveserver/");
            Assert.Equal(HttpStatusCode.NotFound, oldManagement.StatusCode);
        }
        finally
        {
            process?.Kill(entireProcessTree: true);
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task FileMode_ServesVueDashboardAndApi()
    {
        var root = Path.Combine(Path.GetTempPath(), "ls-httpf-" + Guid.NewGuid());
        Directory.CreateDirectory(Path.Combine(root, "sub"));
        File.WriteAllText(Path.Combine(root, "a.txt"), "hello");

        Process? process = null;
        try
        {
            (process, var port) = StartServer(root, "--mode files");
            var baseUrl = "http://127.0.0.1:" + port;
            using var noRedirect = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false });

            var rootResponse = await noRedirect.GetAsync(baseUrl + "/");
            Assert.Equal(HttpStatusCode.Redirect, rootResponse.StatusCode);
            Assert.Equal("/__management/", rootResponse.Headers.Location?.ToString());

            var dashboardResponse = await noRedirect.GetAsync(baseUrl + "/__management/");
            Assert.Equal(HttpStatusCode.OK, dashboardResponse.StatusCode);
            var dashboardHtml = await dashboardResponse.Content.ReadAsStringAsync();
            Assert.Contains("<div id=\"app\"></div>", dashboardHtml);
            Assert.Contains("/__management/assets/", dashboardHtml);
            Assert.DoesNotContain("Directory Explorer", dashboardHtml);
            Assert.DoesNotContain("/__liveserver/", dashboardHtml);

            var spaResponse = await noRedirect.GetAsync(baseUrl + "/__management/files");
            Assert.Equal(HttpStatusCode.OK, spaResponse.StatusCode);
            Assert.Contains("<div id=\"app\"></div>", await spaResponse.Content.ReadAsStringAsync());

            var missingAsset = await noRedirect.GetAsync(
                baseUrl + "/__management/assets/missing-file.js");
            Assert.Equal(HttpStatusCode.NotFound, missingAsset.StatusCode);

            var manifestResponse = await noRedirect.GetAsync(
                baseUrl + "/__management/.liveserver-dashboard.json");
            Assert.Equal(HttpStatusCode.NotFound, manifestResponse.StatusCode);

            var oldUi = await noRedirect.GetAsync(baseUrl + "/__liveserver/");
            Assert.Equal(HttpStatusCode.NotFound, oldUi.StatusCode);

            var oldApi = await noRedirect.GetAsync(baseUrl + "/__liveserver/api/status");
            Assert.Equal(HttpStatusCode.NotFound, oldApi.StatusCode);

            var subRedirect = await noRedirect.GetAsync(baseUrl + "/sub");
            Assert.Equal(HttpStatusCode.Redirect, subRedirect.StatusCode);
            Assert.Equal("/__management/files?path=sub", subRedirect.Headers.Location?.ToString());

            using var http = new HttpClient();
            var fileContent = await http.GetStringAsync(baseUrl + "/a.txt");
            Assert.Equal("hello", fileContent);

            var statusJson = await http.GetStringAsync(baseUrl + "/__management/api/status");
            using (var document = JsonDocument.Parse(statusJson))
            {
                Assert.Equal("files", document.RootElement.GetProperty("mode").GetString());
                Assert.Equal(
                    Path.GetFullPath(root),
                    document.RootElement.GetProperty("root").GetString());
                Assert.Equal(port, document.RootElement.GetProperty("port").GetInt32());
                Assert.Equal("127.0.0.1", document.RootElement.GetProperty("host").GetString());
                Assert.True(document.RootElement.TryGetProperty("cssHotReload", out _));

                var features = document.RootElement.GetProperty("features");
                Assert.True(features.GetProperty("download").GetBoolean());
                Assert.True(features.GetProperty("details").GetBoolean());
                Assert.False(features.GetProperty("upload").GetBoolean());
                Assert.True(features.GetProperty("createFolder").GetBoolean());
            }

            var infoJson = await http.GetStringAsync(baseUrl + "/__management/api/info");
            using (var document = JsonDocument.Parse(infoJson))
            {
                Assert.Equal("1.0.0", document.RootElement.GetProperty("version").GetString());
                Assert.False(string.IsNullOrEmpty(
                    document.RootElement.GetProperty("runtime").GetString()));
                Assert.False(string.IsNullOrEmpty(
                    document.RootElement.GetProperty("os").GetString()));
                Assert.True(document.RootElement.GetProperty("uptimeSeconds").GetInt64() >= 0);
                Assert.Equal(
                    "http://localhost:" + port,
                    document.RootElement.GetProperty("localUrl").GetString());
                Assert.Equal(
                    JsonValueKind.Array,
                    document.RootElement.GetProperty("networkUrls").ValueKind);
            }

            var filesJson = await http.GetStringAsync(baseUrl + "/__management/api/files?path=");
            using (var document = JsonDocument.Parse(filesJson))
            {
                Assert.Equal("", document.RootElement.GetProperty("path").GetString());
                var entries = document.RootElement.GetProperty("entries").EnumerateArray().ToList();
                Assert.Contains(entries, entry =>
                    entry.GetProperty("name").GetString() == "a.txt"
                    && !entry.GetProperty("isDirectory").GetBoolean());
                Assert.Contains(entries, entry =>
                    entry.GetProperty("name").GetString() == "sub"
                    && entry.GetProperty("path").GetString() == "sub"
                    && entry.GetProperty("isDirectory").GetBoolean());
            }

            var subFilesJson = await http.GetStringAsync(
                baseUrl + "/__management/api/files?path=sub");
            using (var document = JsonDocument.Parse(subFilesJson))
            {
                Assert.Equal("sub", document.RootElement.GetProperty("path").GetString());
            }

            var traversal = await noRedirect.GetAsync(
                baseUrl + "/__management/api/files?path=..%2F");
            Assert.Equal(HttpStatusCode.NotFound, traversal.StatusCode);

            using (var uploadResponse = await http.PostAsync(
                baseUrl + "/__management/api/upload?path=&name=x.txt",
                new StringContent("x")))
            {
                Assert.Equal(HttpStatusCode.Forbidden, uploadResponse.StatusCode);
            }

            using (var folderResponse = await http.PostAsync(
                baseUrl + "/__management/api/folders?path=&name=new-folder",
                null))
            {
                Assert.Equal(HttpStatusCode.OK, folderResponse.StatusCode);
            }

            Assert.True(Directory.Exists(Path.Combine(root, "new-folder")));

            using (var duplicateResponse = await http.PostAsync(
                baseUrl + "/__management/api/folders?path=&name=new-folder",
                null))
            {
                Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
            }

            using (var invalidFolder = await http.PostAsync(
                baseUrl + "/__management/api/folders?path=&name=..%2Fevil",
                null))
            {
                Assert.Equal(HttpStatusCode.BadRequest, invalidFolder.StatusCode);
            }
        }
        finally
        {
            process?.Kill(entireProcessTree: true);
            Directory.Delete(root, true);
        }
    }
}
