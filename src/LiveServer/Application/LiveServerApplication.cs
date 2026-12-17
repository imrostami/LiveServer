using LiveServer.Cli;
using LiveServer.Frontend;
using LiveServer.Infrastructure;

namespace LiveServer.Application;

public sealed class LiveServerApplication
{
    private readonly CliOptions _options;
    private readonly string _root;
    private readonly string _version;
    private readonly ConsolePrinter _printer;
    private readonly ConsoleReporter _reporter;
    private readonly BrowserLauncher _browserLauncher;

    public LiveServerApplication(
        CliOptions options,
        string root,
        string version,
        ConsolePrinter printer,
        ConsoleReporter reporter,
        BrowserLauncher browserLauncher)
    {
        _options = options;
        _root = root;
        _version = version;
        _printer = printer;
        _reporter = reporter;
        _browserLauncher = browserLauncher;
    }

    public async Task<int> RunAsync()
    {
        using var cancellation = new CancellationTokenSource();

        ConsoleCancelEventHandler cancelHandler = (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancellation.Cancel();
        };

        Console.CancelKeyPress += cancelHandler;

        try
        {
            return await RunCoreAsync(cancellation.Token);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return 130;
        }
        finally
        {
            Console.CancelKeyPress -= cancelHandler;
        }
    }

    private async Task<int> RunCoreAsync(CancellationToken cancellationToken)
    {
        _reporter.ReportBanner(_options, _root, _version);

        string? dashboardWebRoot = null;

        if (_options.Mode == "files")
        {
            var layout = FrontendLayout.Locate();
            var deploymentRunner = new FrontendDeploymentRunner(
                layout,
                new FrontendDeploymentService(layout),
                _reporter);

            var outcome = await deploymentRunner.RunAsync(cancellationToken);

            if (outcome.Status == FrontendDeploymentStatus.Failed)
            {
                return 1;
            }

            if (outcome.Status == FrontendDeploymentStatus.Canceled)
            {
                return 130;
            }

            dashboardWebRoot = outcome.WebRootDirectory;
        }

        var app = LiveServerHost.Build(
            _options,
            _root,
            _version,
            dashboardWebRoot,
            _printer);

        _reporter.ReportStartup(_options);

        if (_options.Open)
        {
            _browserLauncher.Open(ServerAddresses.GetLocalUrl(_options.Port));
        }

        try
        {
            await app.RunAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }

        return 0;
    }
}
