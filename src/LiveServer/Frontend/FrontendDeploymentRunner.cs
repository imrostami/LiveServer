using LiveServer.Infrastructure;

namespace LiveServer.Frontend;

public enum FrontendDeploymentStatus
{
    Succeeded,
    Failed,
    Canceled
}

public sealed record FrontendDeploymentOutcome(
    FrontendDeploymentStatus Status,
    string? WebRootDirectory);

public sealed class FrontendDeploymentRunner
{
    private readonly FrontendLayout _layout;
    private readonly FrontendDeploymentService _deploymentService;

    public FrontendDeploymentRunner(
        FrontendLayout layout,
        FrontendDeploymentService deploymentService,
        ConsoleReporter reporter)
    {
        _layout = layout;
        _deploymentService = deploymentService;
    }

    public async Task<FrontendDeploymentOutcome> RunAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _deploymentService.DeployAsync(
                _ => { },
                cancellationToken);

            return new FrontendDeploymentOutcome(
                FrontendDeploymentStatus.Succeeded,
                _layout.WebRootDirectory);
        }
        catch (FrontendDeploymentException exception)
        {
            Console.Error.WriteLine();
            ConsoleReporter.ReportFrontendFailure(exception);
            return new FrontendDeploymentOutcome(
                FrontendDeploymentStatus.Failed,
                null);
        }
        catch (OperationCanceledException)
        {
            return new FrontendDeploymentOutcome(
                FrontendDeploymentStatus.Canceled,
                null);
        }
    }
}
