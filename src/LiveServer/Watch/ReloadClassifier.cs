namespace LiveServer.Watch;

public static class ReloadClassifier
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png",
        ".jpg",
        ".jpeg",
        ".gif",
        ".webp",
        ".svg",
        ".ico"
    };

    private static readonly HashSet<string> FontExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".woff",
        ".woff2",
        ".ttf",
        ".otf"
    };

    public static string Classify(string relativePath)
    {
        var extension = Path.GetExtension(relativePath);

        if (extension.Equals(".css", StringComparison.OrdinalIgnoreCase))
        {
            return "css";
        }

        if (ImageExtensions.Contains(extension))
        {
            return "image";
        }

        if (FontExtensions.Contains(extension))
        {
            return "font";
        }

        return "full";
    }
}
