namespace LiveServer.Frontend;

public sealed record FrontendLayout(
    string? FrontendDirectory,
    string WebRootDirectory)
{
    public bool HasSourceProject => FrontendDirectory is not null;

    public static FrontendLayout Locate()
    {
        var baseDirectory = Path.GetFullPath(AppContext.BaseDirectory);

        var bundledWebRoot = Path.Combine(baseDirectory, "wwwroot");
        if (File.Exists(Path.Combine(bundledWebRoot, "index.html")))
        {
            return new FrontendLayout(null, bundledWebRoot);
        }

        var directory = new DirectoryInfo(baseDirectory);

        while (directory is not null)
        {
            var projectDirectory = Path.Combine(directory.FullName, "src", "LiveServer");
            var projectWebRoot = Path.Combine(projectDirectory, "wwwroot");

            if (File.Exists(Path.Combine(projectWebRoot, "index.html")))
            {
                return new FrontendLayout(null, projectWebRoot);
            }

            directory = directory.Parent;
        }

        return new FrontendLayout(null, bundledWebRoot);
    }
}
