using LiveServer.Cli;
using LiveServer.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace LiveServer.ServiceCollectionExtensions;

public static class LiveServerCliServiceCollectionExtensions
{
    public static IServiceCollection AddLiveServerCli(
        this IServiceCollection services,
        CliOptions options,
        ConsolePrinter printer)
    {
        services.AddSingleton(options);
        services.AddSingleton(printer);
        return services;
    }
}
