using LiveServer.Cli;
using LiveServer.Frontend;
using LiveServer.Hosting;

namespace LiveServer.Infrastructure;

public sealed class ConsoleReporter
{
    private readonly ConsolePrinter _printer;

    public ConsoleReporter(ConsolePrinter printer)
    {
        _printer = printer;
    }

    public void ReportBanner(CliOptions options, string root, string version)
    {
        _printer.WriteLine($"  LiveServer v{version}", ConsoleColor.Cyan);
        _printer.WriteLine();
        _printer.Info("MODE", options.Mode == "files" ? "File Server" : "Static Website");
        _printer.Info("ROOT", root);
    }

    public static void ReportFrontendFailure(FrontendDeploymentException exception)
    {
        Console.Error.WriteLine("  Frontend setup failed at stage: " + exception.Stage);
        Console.Error.WriteLine("  " + exception.Message);

        if (!string.IsNullOrWhiteSpace(exception.Output))
        {
            Console.Error.WriteLine();
            Console.Error.WriteLine(exception.Output);
        }
    }

    public void ReportStartup(CliOptions options)
    {
        _printer.WriteLine();

        if (options.Host == "0.0.0.0")
        {
            _printer.WriteLine(
                "  WARNING: server exposed on all interfaces",
                ConsoleColor.Yellow);
        }

        var localUrl = ServerAddresses.GetLocalUrl(options.Port);
        _printer.Info("LOCAL", localUrl);

        foreach (var networkUrl in ServerAddresses.GetNetworkUrls(options.Port))
        {
            _printer.Info("NETWORK", networkUrl);
        }

        if (options.Mode == "files")
        {
            _printer.Info("DASHBOARD", localUrl + ManagementEndpoints.BasePath + "/");
        }

        if (options.Watch)
        {
            _printer.Info("WATCH", "Enabled");
            _printer.Info("CSS HOT", options.CssHotReload ? "Enabled" : "Disabled");
            _printer.WriteLine();
            _printer.WriteLine("  Watching for file changes...");
        }

        _printer.WriteLine();
        _printer.Info("STATUS", "Running");
        _printer.WriteLine();
        _printer.WriteLine("  Press CTRL+C to stop.");
    }
}
