using System.IO;

namespace LiveServer.Services;

public static class PathResolver
{
    private static readonly HashSet<string> SensitiveNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "web.config",
        "appsettings.json",
        "appsettings.development.json",
        ".env",
        "secrets.json"
    };

    public static string ResolveRoot(string? input)
    {
        var raw = string.IsNullOrWhiteSpace(input)
            ? Environment.CurrentDirectory
            : input;

        return Path.GetFullPath(raw);
    }

    public static string? ResolveWithinRoot(
        string root,
        string relativeUrlPath)
    {
        if (string.IsNullOrEmpty(root))
        {
            return null;
        }

        var canonicalRoot = Path.GetFullPath(root);

        if (!Directory.Exists(canonicalRoot))
        {
            return null;
        }

        var decoded = Uri.UnescapeDataString(relativeUrlPath ?? string.Empty);

        if (decoded.Contains("..", StringComparison.Ordinal))
        {
            return null;
        }

        var cleaned = decoded.TrimStart('/')
            .Replace('\\', '/');

        while (cleaned.Contains("//", StringComparison.Ordinal))
        {
            cleaned = cleaned.Replace("//", "/");
        }

        var osRelativePath = cleaned.Replace('/', Path.DirectorySeparatorChar);
        var combined = Path.GetFullPath(Path.Combine(canonicalRoot, osRelativePath));

        var rootWithSeparator = canonicalRoot.EndsWith(Path.DirectorySeparatorChar)
            ? canonicalRoot
            : canonicalRoot + Path.DirectorySeparatorChar;

        if (!combined.Equals(canonicalRoot, StringComparison.OrdinalIgnoreCase)
            && !combined.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return combined;
    }

    public static bool IsHiddenOrSensitive(string fullPath, string root)
    {
        var name = Path.GetFileName(fullPath);

        if (string.IsNullOrEmpty(name))
        {
            return false;
        }

        if (name.StartsWith('.'))
        {
            return true;
        }

        return SensitiveNames.Contains(name);
    }
}
