namespace LiveServer.Frontend;

public sealed record FrontendStage(
    int Index,
    int Total,
    string Message);

public sealed record FrontendDeploymentResult(
    int TotalStages,
    bool DependenciesInstalled);

public sealed class FrontendDeploymentException : Exception
{
    public FrontendDeploymentException(
        string stage,
        string message,
        string? output = null)
        : base(message)
    {
        Stage = stage;
        Output = output;
    }

    public string Stage { get; }

    public string? Output { get; }
}
