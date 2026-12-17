using LiveServer.Cli;
using LiveServer.Watch;
using Microsoft.Extensions.DependencyInjection;

namespace LiveServer.ServiceCollectionExtensions;

public static class WatchModeServiceCollectionExtensions
{
    public static IServiceCollection AddWatchModeServices(
        this IServiceCollection services,
        string rootPath,
        CliOptions options)
    {
        services.AddSingleton(new WatchOptions
        {
            RootPath = rootPath,
            Ignore = options.WatchIgnore,
            Include = options.WatchInclude
        });

        services.AddSingleton<FileWatcherService>();
        services.AddSingleton<LiveReloadHub>();
        services.AddHostedService<LiveReloadCoordinator>();
        return services;
    }
}
