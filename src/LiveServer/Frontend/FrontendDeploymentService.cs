using LiveServer.Services;

namespace LiveServer.Frontend;

public sealed class FrontendDeploymentService
{
    public const string ManifestFileName = ".liveserver-dashboard.json";

    private readonly FrontendLayout _layout;

    public FrontendDeploymentService(FrontendLayout layout, string? searchPath = null)
    {
        _layout = layout;
    }

    public Task<FrontendDeploymentResult> DeployAsync(
        Action<FrontendStage> onStage,
        CancellationToken cancellationToken)
    {
        onStage(new FrontendStage(1, 2, "Checking dashboard assets..."));

        var webRootDirectory = _layout.WebRootDirectory;
        var indexFile = Path.Combine(webRootDirectory, "index.html");

        if (!File.Exists(indexFile))
        {
            throw new FrontendDeploymentException(
                "Checking dashboard assets",
                "No prebuilt dashboard assets were found at "
                + webRootDirectory
                + ". Build LiveServer with its bundled wwwroot assets.");
        }

        return Task.FromResult(
            new FrontendDeploymentResult(TotalStages: 2, DependenciesInstalled: false));
    }
}
