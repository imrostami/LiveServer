using System.Text;
using Microsoft.AspNetCore.Http;

namespace LiveServer.Watch;

public static class LiveReloadMiddleware
{
    public static async Task InvokeAsync(HttpContext context, Func<Task> next)
    {
        var requestPath = context.Request.Path.Value ?? string.Empty;

        if (context.Request.Method != "GET"
            || requestPath.StartsWith(
                "/__liveserver/",
                StringComparison.OrdinalIgnoreCase))
        {
            await next();
            return;
        }

        var originalBody = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        try
        {
            await next();

            buffer.Position = 0;
            var contentType = context.Response.ContentType ?? string.Empty;

            if (!contentType.Contains(
                    "text/html",
                    StringComparison.OrdinalIgnoreCase))
            {
                await buffer.CopyToAsync(originalBody);
                return;
            }

            using var reader = new StreamReader(buffer, leaveOpen: true);
            var html = await reader.ReadToEndAsync();
            var injectedHtml = InsertReloadScript(html);
            var bytes = Encoding.UTF8.GetBytes(injectedHtml);

            context.Response.ContentLength = bytes.Length;
            await originalBody.WriteAsync(bytes);
        }
        finally
        {
            context.Response.Body = originalBody;
        }
    }

    public static string InsertReloadScript(string html)
    {
        const string scriptTag = "<script src=\"/__liveserver/client.js\"></script>";

        if (html.Contains("/__liveserver/client.js", StringComparison.Ordinal))
        {
            return html;
        }

        var bodyEndIndex = html.LastIndexOf(
            "</body>",
            StringComparison.OrdinalIgnoreCase);

        return bodyEndIndex >= 0
            ? html.Insert(bodyEndIndex, scriptTag)
            : html + scriptTag;
    }
}
