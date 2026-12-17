using LiveServer.Cli;
using LiveServer.Hosting;
using LiveServer.Infrastructure;
using LiveServer.ServiceCollectionExtensions;
using Microsoft.Extensions.FileProviders;

namespace LiveServer.Application;

public static class LiveServerHost
{
    public static WebApplication Build(
        CliOptions options,
        string root,
        string version,
        string? dashboardWebRoot,
        ConsolePrinter printer)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = root,
            WebRootPath = root
        });

        var configurationFileProvider = new PhysicalFileProvider(AppContext.BaseDirectory);

        builder.Configuration.AddJsonFile(
            configurationFileProvider,
            "appsettings.json",
            optional: true,
            reloadOnChange: true);

        var hostUrl = options.Host == "0.0.0.0"
            ? "http://0.0.0.0"
            : "http://" + options.Host;

        builder.WebHost.UseUrls(hostUrl + ":" + options.Port);

        builder.Services
            .AddLiveServerCli(options, printer)
            .AddFileBrowser()
            .AddFileServer(options);

        if (options.Watch)
        {
            builder.Services.AddWatchModeServices(root, options);
        }

        var app = builder.Build();

        app.Lifetime.ApplicationStopped.Register(configurationFileProvider.Dispose);

        if (options.Mode == "files")
        {
            FileServerPipeline.Configure(app, options, root, version, dashboardWebRoot!);
        }
        else
        {
            StaticWebsitePipeline.Configure(app, options, root);
        }

        return app;
    }
}
