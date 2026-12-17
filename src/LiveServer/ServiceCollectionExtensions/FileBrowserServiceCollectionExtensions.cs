using LiveServer.Services;
using Microsoft.Extensions.DependencyInjection;

namespace LiveServer.ServiceCollectionExtensions;

public static class FileBrowserServiceCollectionExtensions
{
    public static IServiceCollection AddFileBrowser(this IServiceCollection services)
    {
        services.AddSingleton<FileBrowserService>();
        return services;
    }
}
