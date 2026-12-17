using LiveServer.Cli;
using LiveServer.Watch;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace LiveServer.Hosting;

public static class StaticWebsitePipeline
{
    public static void Configure(
        WebApplication app,
        CliOptions options,
        string root)
    {
        var hub = options.Watch
            ? app.Services.GetRequiredService<LiveReloadHub>()
            : null;

        if (options.Watch)
        {
            app.Use((context, next) => LiveReloadMiddleware.InvokeAsync(context, next));
        }

        app.UseDefaultFiles();

        app.UseStaticFiles(new StaticFileOptions
        {
            RequestPath = string.Empty,
            ServeUnknownFileTypes = false,
            OnPrepareResponse = (sendContext) =>
            {
                sendContext.Context.Response.Headers.CacheControl =
                    "public,max-age=3600";
            }
        });

        if (options.Browse)
        {
            app.UseDirectoryBrowser(new DirectoryBrowserOptions
            {
                RequestPath = string.Empty
            });
        }

        var indexPath = Path.Combine(root, "index.html");

        if (File.Exists(indexPath))
        {
            app.MapGet("/", async (HttpContext context) =>
            {
                context.Response.ContentType = "text/html; charset=utf-8";
                await context.Response.SendFileAsync(indexPath);
            });
        }

        if (options.Spa)
        {
            app.MapFallback(async (HttpContext context) =>
            {
                if (File.Exists(indexPath))
                {
                    context.Response.ContentType = "text/html";
                    await context.Response.SendFileAsync(indexPath);
                }
                else
                {
                    context.Response.StatusCode = 404;
                }
            });
        }

        if (options.Watch && hub is not null)
        {
            LiveReloadEndpoints.Map(app, hub);
        }
    }
}
