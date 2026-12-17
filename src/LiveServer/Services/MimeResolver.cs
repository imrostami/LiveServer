using Microsoft.AspNetCore.StaticFiles;

namespace LiveServer.Services;

public static class MimeResolver
{
    private static readonly FileExtensionContentTypeProvider Provider = new();

    static MimeResolver()
    {
        var mappings = Provider.Mappings;

        if (!mappings.ContainsKey(".webp"))
        {
            mappings[".webp"] = "image/webp";
        }

        if (!mappings.ContainsKey(".woff2"))
        {
            mappings[".woff2"] = "font/woff2";
        }
    }

    public static string GetContentType(string path)
    {
        if (Provider.TryGetContentType(path, out var contentType))
        {
            return contentType;
        }

        return "application/octet-stream";
    }
}
