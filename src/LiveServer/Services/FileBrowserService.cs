using System.IO;

namespace LiveServer.Services;

public sealed record FileEntry(
    string Name,
    string RelativePath,
    bool IsDirectory,
    long Size,
    DateTimeOffset LastModified);

public sealed class FileBrowserService
{
    public IReadOnlyList<FileEntry> List(
        string root,
        string relativePath)
    {
        var fullPath = PathResolver.ResolveWithinRoot(root, relativePath);

        if (fullPath is null || !Directory.Exists(fullPath))
        {
            return Array.Empty<FileEntry>();
        }

        var entries = new List<FileEntry>();
        var directory = new DirectoryInfo(fullPath);

        foreach (var child in directory.EnumerateDirectories())
        {
            entries.Add(new FileEntry(
                child.Name,
                CombineRelative(relativePath, child.Name) + "/",
                true,
                0,
                child.LastWriteTimeUtc));
        }

        foreach (var child in directory.EnumerateFiles())
        {
            entries.Add(new FileEntry(
                child.Name,
                CombineRelative(relativePath, child.Name),
                false,
                child.Length,
                child.LastWriteTimeUtc));
        }

        return entries
            .OrderBy(entry => !entry.IsDirectory)
            .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static string CombineRelative(
        string relativePath,
        string name)
    {
        var basePath = (relativePath ?? string.Empty).Trim('/');

        if (string.IsNullOrEmpty(basePath))
        {
            return name;
        }

        return basePath + "/" + name;
    }

    public static string GetBreadcrumbs(string relativePath)
    {
        var parts = (relativePath ?? string.Empty)
            .Trim('/')
            .Split('/', StringSplitOptions.RemoveEmptyEntries);

        return string.Join(" / ", parts);
    }
}
