using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using LiveServer.Cli;
using LiveServer.Infrastructure;
using LiveServer.Services;
using LiveServer.Watch;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace LiveServer.Hosting;

public static class ManagementEndpoints
{
    public const string BasePath = "/__management";

    private static readonly JsonSerializerOptions MetricsJsonOptions =
        new(JsonSerializerDefaults.Web);

    public static void Map(
        WebApplication app,
        CliOptions options,
        string root,
        string version,
        string webRoot,
        LiveReloadHub? hub)
    {
        var fileServerSettings = app.Services.GetRequiredService<FileServerSettings>();
        var metrics = app.Services.GetRequiredService<MetricsService>();
        var addressState = app.Services.GetRequiredService<ServerAddressState>();

        app.MapGet("/", () => Results.Redirect(BasePath + "/"));

        app.MapGet(BasePath, async (HttpContext context) =>
        {
            var requestPath = context.Request.Path.Value ?? string.Empty;

            if (!requestPath.EndsWith('/'))
            {
                context.Response.Redirect(BasePath + "/");
                return;
            }

            await ServeIndexAsync(context, webRoot);
        });

        var api = app.MapGroup(BasePath + "/api");

        api.MapGet("/status", () =>
        {
            var status = new ServerStatusDto(
                options.Mode,
                root,
                addressState.Port,
                options.Host,
                options.Watch,
                hub?.ClientCount ?? 0,
                options.CssHotReload,
                new FileFeaturesDto(
                    fileServerSettings.EnableDownload,
                    fileServerSettings.EnableDetails,
                    fileServerSettings.EnableUpload,
                    fileServerSettings.EnableCreateFolder));

            return Results.Json(status);
        });

        api.MapGet("/info", () =>
        {
            using var process = Process.GetCurrentProcess();
            var uptimeSeconds = (long)Math.Max(
                0,
                (DateTime.Now - process.StartTime).TotalSeconds);

            var info = new ServerInfoDto(
                version,
                RuntimeInformation.FrameworkDescription,
                RuntimeInformation.OSDescription,
                uptimeSeconds,
                addressState.Port,
                options.Mode,
                ServerAddresses.GetLocalUrl(addressState.Port),
                ServerAddresses.GetNetworkUrls(addressState.Port));

            return Results.Json(info);
        });

        api.MapGet("/metrics/stream", async (HttpContext context) =>
        {
            context.Response.Headers.ContentType = "text/event-stream; charset=utf-8";
            context.Response.Headers.CacheControl = "no-cache, no-transform";
            context.Response.Headers["X-Accel-Buffering"] = "no";

            var cancellationToken = context.RequestAborted;

            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    var sample = metrics.Sample();
                    var json = JsonSerializer.Serialize(sample, MetricsJsonOptions);

                    await context.Response.WriteAsync(
                        "data: " + json + "\n\n",
                        cancellationToken);
                    await context.Response.Body.FlushAsync(cancellationToken);
                    await Task.Delay(1000, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
            }
        });

        api.MapGet("/files", (HttpContext context) =>
        {
            var path = context.Request.Query["path"].ToString();
            var fullPath = PathResolver.ResolveWithinRoot(root, path);

            if (fullPath is null || !Directory.Exists(fullPath))
            {
                return Results.Json(
                    new { error = "Directory not found" },
                    statusCode: StatusCodes.Status404NotFound);
            }

            var entries = new FileBrowserService().List(root, path);

            var list = entries
                .Select(entry => new FileEntryDto(
                    entry.Name,
                    entry.RelativePath.TrimEnd('/'),
                    entry.IsDirectory,
                    entry.Size,
                    entry.LastModified.ToUnixTimeMilliseconds()))
                .ToList();

            return Results.Json(new FileListDto(path, list));
        });

        api.MapGet("/download", async (HttpContext context) =>
        {
            if (!fileServerSettings.EnableDownload)
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            var path = context.Request.Query["path"].ToString();
            var fullPath = PathResolver.ResolveWithinRoot(root, path);

            if (fullPath is null || !File.Exists(fullPath))
            {
                context.Response.StatusCode = 404;
                return;
            }

            var fileName = Path.GetFileName(fullPath);

            context.Response.Headers.ContentDisposition =
                "attachment; filename=\"" + fileName + "\"";
            context.Response.ContentType = MimeResolver.GetContentType(fullPath);
            metrics.AddDownload(new FileInfo(fullPath).Length);
            await context.Response.SendFileAsync(fullPath);
        });

        api.MapPost("/upload", async (HttpContext context) =>
        {
            if (!fileServerSettings.EnableUpload)
            {
                return Results.Json(
                    new { error = "Upload is disabled" },
                    statusCode: StatusCodes.Status403Forbidden);
            }

            var folderPath = context.Request.Query["path"].ToString();
            var folderFullPath = PathResolver.ResolveWithinRoot(root, folderPath);

            if (folderFullPath is null || !Directory.Exists(folderFullPath))
            {
                return Results.Json(
                    new { error = "Directory not found" },
                    statusCode: StatusCodes.Status404NotFound);
            }

            var rawName = context.Request.Query["name"].ToString();

            if (!TryNormalizeName(rawName, out var fileName))
            {
                return Results.Json(
                    new { error = "Invalid file name" },
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var relativeTarget = FileBrowserService.CombineRelative(folderPath, fileName);
            var targetFullPath = PathResolver.ResolveWithinRoot(root, relativeTarget);

            if (targetFullPath is null)
            {
                return Results.Json(
                    new { error = "Invalid path" },
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var maxRequestBodySize = context.Features.Get<IHttpMaxRequestBodySizeFeature>();

            if (maxRequestBodySize is { IsReadOnly: false })
            {
                maxRequestBodySize.MaxRequestBodySize = null;
            }

            var savedFullPath = ResolveUniquePath(targetFullPath);
            long totalBytes = 0;

            try
            {
                await using var output = new FileStream(
                    savedFullPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    81920,
                    useAsync: true);

                var buffer = new byte[81920];
                int read;

                while ((read = await context.Request.Body.ReadAsync(
                           buffer,
                           context.RequestAborted)) > 0)
                {
                    await output.WriteAsync(
                        buffer.AsMemory(0, read),
                        context.RequestAborted);
                    totalBytes += read;
                    metrics.AddUpload(read);
                }
            }
            catch (OperationCanceledException)
            {
                TryDelete(savedFullPath);
                return Results.StatusCode(StatusCodes.Status400BadRequest);
            }
            catch (IOException)
            {
                TryDelete(savedFullPath);
                return Results.Json(
                    new { error = "Failed to save file" },
                    statusCode: StatusCodes.Status500InternalServerError);
            }

            var savedName = Path.GetFileName(savedFullPath);
            var savedRelative = FileBrowserService.CombineRelative(folderPath, savedName);

            return Results.Json(new FileUploadDto(savedName, savedRelative, totalBytes));
        });

        api.MapPost("/folders", (HttpContext context) =>
        {
            if (!fileServerSettings.EnableCreateFolder)
            {
                return Results.Json(
                    new { error = "Folder creation is disabled" },
                    statusCode: StatusCodes.Status403Forbidden);
            }

            var parentPath = context.Request.Query["path"].ToString();
            var parentFullPath = PathResolver.ResolveWithinRoot(root, parentPath);

            if (parentFullPath is null || !Directory.Exists(parentFullPath))
            {
                return Results.Json(
                    new { error = "Directory not found" },
                    statusCode: StatusCodes.Status404NotFound);
            }

            var rawName = context.Request.Query["name"].ToString().Trim();

            if (!TryNormalizeName(rawName, out var folderName))
            {
                return Results.Json(
                    new { error = "Invalid folder name" },
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var relativeTarget = FileBrowserService.CombineRelative(parentPath, folderName);
            var targetFullPath = PathResolver.ResolveWithinRoot(root, relativeTarget);

            if (targetFullPath is null)
            {
                return Results.Json(
                    new { error = "Invalid path" },
                    statusCode: StatusCodes.Status400BadRequest);
            }

            if (Directory.Exists(targetFullPath) || File.Exists(targetFullPath))
            {
                return Results.Json(
                    new { error = "A file or folder with that name already exists" },
                    statusCode: StatusCodes.Status409Conflict);
            }

            try
            {
                Directory.CreateDirectory(targetFullPath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return Results.Json(
                    new { error = "Failed to create folder" },
                    statusCode: StatusCodes.Status500InternalServerError);
            }

            return Results.Json(new FileFolderDto(folderName, relativeTarget));
        });

        app.MapGet(BasePath + "/{**path}", async (HttpContext context, string? path) =>
        {
            var relativePath = (path ?? string.Empty).Trim('/');

            if (IsApiPath(relativePath))
            {
                context.Response.StatusCode = 404;
                return;
            }

            if (relativePath.Length > 0 && IsHiddenPath(relativePath))
            {
                context.Response.StatusCode = 404;
                return;
            }

            if (relativePath.Length > 0)
            {
                var fullPath = PathResolver.ResolveWithinRoot(webRoot, relativePath);

                if (fullPath is not null && File.Exists(fullPath))
                {
                    context.Response.ContentType = MimeResolver.GetContentType(fullPath);
                    await context.Response.SendFileAsync(fullPath);
                    return;
                }

                if (Path.HasExtension(relativePath))
                {
                    context.Response.StatusCode = 404;
                    return;
                }
            }

            await ServeIndexAsync(context, webRoot);
        });
    }

    private static bool TryNormalizeName(string rawName, out string name)
    {
        name = Path.GetFileName(rawName);

        if (string.IsNullOrWhiteSpace(name)
            || name is "." or ".."
            || rawName.Contains('/')
            || rawName.Contains('\\')
            || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            name = string.Empty;
            return false;
        }

        return true;
    }

    private static string ResolveUniquePath(string fullPath)
    {
        if (!File.Exists(fullPath))
        {
            return fullPath;
        }

        var directory = Path.GetDirectoryName(fullPath) ?? string.Empty;
        var name = Path.GetFileNameWithoutExtension(fullPath);
        var extension = Path.GetExtension(fullPath);

        for (var index = 1; index < 10000; index++)
        {
            var candidate = Path.Combine(
                directory,
                name + " (" + index + ")" + extension);

            if (!File.Exists(candidate))
            {
                return candidate;
            }
        }

        return Path.Combine(
            directory,
            name + "-" + Guid.NewGuid().ToString("N") + extension);
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static bool IsApiPath(string relativePath)
    {
        return relativePath.Equals("api", StringComparison.OrdinalIgnoreCase)
            || relativePath.StartsWith("api/", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsHiddenPath(string relativePath)
    {
        foreach (var segment in relativePath.Split('/'))
        {
            if (segment.StartsWith('.'))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task ServeIndexAsync(HttpContext context, string webRoot)
    {
        var indexPath = Path.Combine(webRoot, "index.html");

        if (!File.Exists(indexPath))
        {
            context.Response.StatusCode = 404;
            await context.Response.WriteAsync("Dashboard assets are not available.");
            return;
        }

        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.SendFileAsync(indexPath);
    }
}
