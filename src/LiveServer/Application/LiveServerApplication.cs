using LiveServer.Cli;
using LiveServer.Frontend;
using LiveServer.Infrastructure;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using System.Net.Sockets;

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

        var options = _options;
        WebApplication app = LiveServerHost.Build(
            options,
            _root,
            _version,
            dashboardWebRoot,
            _printer);

        try
        {
            await app.StartAsync(cancellationToken);
        }
        catch (Exception exception) when (
            options.Port != 0
            && IsAddressInUse(exception))
        {
            await app.DisposeAsync();

            _printer.WriteLine(
                "  WARNING: requested port " + options.Port
                    + " was unavailable; using an OS-assigned port.",
                ConsoleColor.Yellow);

            options = options with { Port = 0 };

            app = LiveServerHost.Build(
                options,
                _root,
                _version,
                dashboardWebRoot,
                _printer);

            await app.StartAsync(cancellationToken);
        }

        var actualPort = GetBoundPort(app);

        options = options with { Port = actualPort };

        var addressState = app.Services.GetRequiredService<ServerAddressState>();
        addressState.Host = options.Host;
        addressState.Port = actualPort;

        _reporter.ReportStartup(options);

        if (options.Open)
        {
            _browserLauncher.Open(ServerAddresses.GetLocalUrl(actualPort));
        }

        try
        {
            await app.WaitForShutdownAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }

        await app.DisposeAsync();

        return 0;
    }

    private static int GetBoundPort(WebApplication app)
    {
        foreach (var url in app.Urls)
        {
            if (Uri.TryCreate(url, UriKind.Absolute, out var uri)
                && uri.Port > 0)
            {
                return uri.Port;
            }
        }

        var server = app.Services.GetRequiredService<IServer>();
        var feature = server.Features.Get<IServerAddressesFeature>();

        if (feature is not null)
        {
            foreach (var address in feature.Addresses)
            {
                if (Uri.TryCreate(address, UriKind.Absolute, out var uri)
                    && uri.Port > 0)
                {
                    return uri.Port;
                }
            }
        }

        throw new InvalidOperationException(
            "Unable to determine the port assigned to LiveServer.");
    }

    private static bool IsAddressInUse(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is SocketException socketException
                && socketException.SocketErrorCode == SocketError.AddressAlreadyInUse)
            {
                return true;
            }

            if (current is IOException
                && current.Message.Contains(
                    "address already in use",
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}