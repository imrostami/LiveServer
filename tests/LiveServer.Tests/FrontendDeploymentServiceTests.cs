using LiveServer.Frontend;

namespace LiveServer.Tests;

public class FrontendDeploymentServiceTests
{
    [Fact]
    public async Task DeployAsync_PrebuiltAssets_ValidatesWithoutNode()
    {
        var temp = CreateTempDirectory("ls-frontend");
        var webRoot = Path.Combine(temp, "wwwroot");

        try
        {
            Directory.CreateDirectory(webRoot);
            File.WriteAllText(Path.Combine(webRoot, "index.html"), "prebuilt dashboard");

            var stages = new List<FrontendStage>();
            var service = new FrontendDeploymentService(
                new FrontendLayout(null, webRoot),
                string.Empty);

            var result = await service.DeployAsync(stages.Add, CancellationToken.None);

            Assert.Equal(2, result.TotalStages);
            Assert.False(result.DependenciesInstalled);
            Assert.Single(stages);
            Assert.Equal("Checking dashboard assets...", stages[0].Message);
        }
        finally
        {
            Directory.Delete(temp, recursive: true);
        }
    }

    [Fact]
    public async Task DeployAsync_PrebuiltAssetsMissing_Fails()
    {
        var temp = CreateTempDirectory("ls-frontend");
        var webRoot = Path.Combine(temp, "wwwroot");

        try
        {
            Directory.CreateDirectory(webRoot);

            var service = new FrontendDeploymentService(
                new FrontendLayout(null, webRoot),
                string.Empty);

            var exception = await Assert.ThrowsAsync<FrontendDeploymentException>(
                () => service.DeployAsync(_ => { }, CancellationToken.None));

            Assert.Equal("Checking dashboard assets", exception.Stage);
        }
        finally
        {
            Directory.Delete(temp, recursive: true);
        }
    }

    private static string CreateTempDirectory(string prefix)
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            prefix + "-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
