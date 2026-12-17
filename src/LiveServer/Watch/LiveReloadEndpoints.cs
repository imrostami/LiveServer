using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace LiveServer.Watch;

public static class LiveReloadEndpoints
{
    private static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(15);

    public static void Map(WebApplication app, LiveReloadHub hub)
    {
        app.MapGet("/__liveserver/events", async (HttpContext context) =>
        {
            context.Response.Headers.ContentType = "text/event-stream";
            context.Response.Headers.CacheControl = "no-cache";
            context.Response.Headers.Connection = "keep-alive";

            var id = Guid.NewGuid().ToString();
            hub.Add(id, context.Response);

            try
            {
                await context.Response.WriteAsync(
                    "event: status\ndata: {\"clients\":1}\n\n",
                    context.RequestAborted);
                await context.Response.Body.FlushAsync(context.RequestAborted);

                while (!context.RequestAborted.IsCancellationRequested)
                {
                    await Task.Delay(HeartbeatInterval, context.RequestAborted);
                    await context.Response.WriteAsync(
                        ": heartbeat\n\n",
                        context.RequestAborted);
                    await context.Response.Body.FlushAsync(context.RequestAborted);
                }
            }
            finally
            {
                hub.Remove(id);
            }
        });

        app.MapGet("/__liveserver/client.js", () =>
            Results.Text(ReloadClientScript.Content, "application/javascript"));
    }
}
