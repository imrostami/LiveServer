namespace LiveServer.Infrastructure;

public static class CliHelp
{
    public static void WriteHelp(string version)
    {
        Console.WriteLine($"LiveServer v{version}");
        Console.WriteLine();
        Console.WriteLine("Usage: liveserver [directory] [options]");
        Console.WriteLine();
        Console.WriteLine("Options:");
        Console.WriteLine("  --port <n>            Port number (default 8080)");
        Console.WriteLine("  --host <addr>         Host address (default localhost)");
        Console.WriteLine("  --root <dir>          Root directory");
        Console.WriteLine("  --mode <static|files> Serving mode (default static)");
        Console.WriteLine("  --open                Open browser on start");
        Console.WriteLine("  --browse              Enable directory browsing (static mode)");
        Console.WriteLine("  --spa                 Enable SPA fallback");
        Console.WriteLine("  --quiet               Quiet mode");
        Console.WriteLine("  --no-color            Disable colored output");
        Console.WriteLine("  --watch               Enable live reload (static mode)");
        Console.WriteLine("  --watch-ignore <list> Ignored dirs (comma-separated)");
        Console.WriteLine("  --watch-include <list> Included patterns (comma-separated)");
        Console.WriteLine("  --no-css-hot-reload   Disable CSS hot reload");
        Console.WriteLine("  --allow-download      Allow file downloads in File Server mode (default true)");
        Console.WriteLine("  --allow-details       Allow file details in File Server mode (default true)");
        Console.WriteLine("  --allow-upload        Allow file uploads in File Server mode (default false)");
        Console.WriteLine("  --allow-create-dir    Allow directory creation in File Server mode (default true)");
        Console.WriteLine("  --config <path>       JSON config file (default liveserver.json in current dir)");
        Console.WriteLine("  --help                Show help");
        Console.WriteLine("  --version             Show version");
    }

    public static void WriteVersion(string version)
    {
        Console.WriteLine($"LiveServer v{version}");
    }

    public static void WriteError(string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(message);
        Console.ResetColor();
    }
}
