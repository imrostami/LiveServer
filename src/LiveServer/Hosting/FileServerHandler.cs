using LiveServer.Services;
using Microsoft.AspNetCore.Http;

namespace LiveServer.Hosting;

public static class FileServerHandler
{
    public static async Task HandleAsync(HttpContext context, string root)
    {
        var path = context.Request.Path.Value ?? "/";

        if (IsReservedPath(path))
        {
            context.Response.StatusCode = 404;
            return;
        }

        var fullPath = PathResolver.ResolveWithinRoot(root, path);

        if (fullPath is null)
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsync("Invalid path");
            return;
        }

        if (File.Exists(fullPath))
        {
            var isDownload = context.Request.Query.ContainsKey("download");
            context.Response.ContentType = MimeResolver.GetContentType(fullPath);

            if (isDownload)
            {
                var fileName = Path.GetFileName(fullPath);
                context.Response.Headers.ContentDisposition =
                    "attachment; filename=\"" + fileName + "\"";
            }

            var length = new FileInfo(fullPath).Length;
            var metrics = context.RequestServices.GetService(typeof(MetricsService)) as MetricsService;
            metrics?.AddDownload(length);

            await context.Response.SendFileAsync(fullPath);
            return;
        }

        if (Directory.Exists(fullPath))
        {
            var relativePath = path.Trim('/');
            var target = relativePath.Length == 0
                ? ManagementEndpoints.BasePath + "/"
                : ManagementEndpoints.BasePath + "/files?path="
                    + Uri.EscapeDataString(relativePath);

            context.Response.Redirect(target);
            return;
        }

        context.Response.StatusCode = 404;
        await context.Response.WriteAsync("Not found");
    }

    private static bool IsReservedPath(string path)
    {
        if (path.Equals(ManagementEndpoints.BasePath, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(
                ManagementEndpoints.BasePath + "/",
                StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return path.StartsWith("/__liveserver/", StringComparison.OrdinalIgnoreCase);
    }
}
