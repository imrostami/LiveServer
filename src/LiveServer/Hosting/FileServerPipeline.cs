using LiveServer.Cli;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace LiveServer.Hosting;

public static class FileServerPipeline
{
    public static void Configure(
        WebApplication app,
        CliOptions options,
        string root,
        string version,
        string dashboardWebRoot)
    {
        ManagementEndpoints.Map(
            app,
            options,
            root,
            version,
            dashboardWebRoot,
            hub: null);

        app.MapGet("/{*path}", async (HttpContext context) =>
        {
            await FileServerHandler.HandleAsync(context, root);
        });
    }
}
