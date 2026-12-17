using LiveServer.Cli;
using LiveServer.Services;
using Microsoft.Extensions.DependencyInjection;

namespace LiveServer.ServiceCollectionExtensions;

public static class FileServerServiceCollectionExtensions
{
    public static IServiceCollection AddFileServer(
        this IServiceCollection services,
        CliOptions options)
    {
        var fileServerSettings = new FileServerSettings
        {
            EnableDownload = options.AllowDownload,
            EnableDetails = options.AllowDetails,
            EnableUpload = options.AllowUpload,
            EnableCreateFolder = options.AllowCreateDir
        };

        services.AddSingleton(fileServerSettings);
        services.AddSingleton<MetricsService>();
        return services;
    }
}
