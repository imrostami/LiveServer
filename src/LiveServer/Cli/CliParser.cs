using System.CommandLine;
using LiveServer.Services;

namespace LiveServer.Cli;

public static class CliParser
{
    public static CliOptions Parse(
        string[] args,
        out bool showHelp,
        out bool showVersion,
        out string? error,
        CliOptions? defaults = null)
    {
        showHelp = false;
        showVersion = false;
        error = null;

        defaults ??= new CliOptions();

        if (args.Contains("--help")
            || args.Contains("-h")
            || args.Contains("/?"))
        {
            showHelp = true;
            return new CliOptions();
        }

        if (args.Contains("--version")
            || args.Contains("-v"))
        {
            showVersion = true;
            return new CliOptions();
        }

        var baseDefaults = defaults;

        var directoryArg = new Argument<string?>("directory")
        {
            Description = "Directory to serve",
            DefaultValueFactory = _ => null
        };

        var portOption = new Option<int>("--port")
        {
            Description = "Port number",
            DefaultValueFactory = _ => baseDefaults.Port
        };

        var hostOption = new Option<string>("--host")
        {
            Description = "Host address",
            DefaultValueFactory = _ => baseDefaults.Host
        };

        var rootOption = new Option<string?>("--root")
        {
            Description = "Root directory",
            DefaultValueFactory = _ => baseDefaults.RootPath
        };

        var modeOption = new Option<string>("--mode")
        {
            Description = "Serving mode: static or files",
            DefaultValueFactory = _ => baseDefaults.Mode
        };

        var openOption = new Option<bool>("--open")
        {
            Description = "Open browser on start",
            DefaultValueFactory = _ => baseDefaults.Open
        };

        var browseOption = new Option<bool>("--browse")
        {
            Description = "Enable directory browsing (static mode)",
            DefaultValueFactory = _ => baseDefaults.Browse
        };

        var spaOption = new Option<bool>("--spa")
        {
            Description = "Enable SPA fallback",
            DefaultValueFactory = _ => baseDefaults.Spa
        };

        var quietOption = new Option<bool>("--quiet")
        {
            Description = "Quiet mode",
            DefaultValueFactory = _ => baseDefaults.Quiet
        };

        var noColorOption = new Option<bool>("--no-color")
        {
            Description = "Disable colored output",
            DefaultValueFactory = _ => baseDefaults.NoColor
        };

        var watchOption = new Option<bool>("--watch")
        {
            Description = "Enable live reload (static mode only)",
            DefaultValueFactory = _ => baseDefaults.Watch
        };

        var watchIgnoreOption = new Option<string>("--watch-ignore")
        {
            Description = "Comma-separated ignored dirs",
            DefaultValueFactory = _ => baseDefaults.WatchIgnore
        };

        var watchIncludeOption = new Option<string>("--watch-include")
        {
            Description = "Comma-separated include patterns",
            DefaultValueFactory = _ => baseDefaults.WatchInclude
        };

        var noCssHotOption = new Option<bool>("--no-css-hot-reload")
        {
            Description = "Disable CSS hot reload",
            DefaultValueFactory = _ => !baseDefaults.CssHotReload
        };

        var allowDownloadOption = new Option<bool>("--allow-download")
        {
            Description = "Allow file downloads in File Server mode",
            DefaultValueFactory = _ => baseDefaults.AllowDownload
        };

        var allowDetailsOption = new Option<bool>("--allow-details")
        {
            Description = "Allow file details in File Server mode",
            DefaultValueFactory = _ => baseDefaults.AllowDetails
        };

        var allowUploadOption = new Option<bool>("--allow-upload")
        {
            Description = "Allow file uploads in File Server mode",
            DefaultValueFactory = _ => baseDefaults.AllowUpload
        };

        var allowCreateDirOption = new Option<bool>("--allow-create-dir")
        {
            Description = "Allow directory creation in File Server mode",
            DefaultValueFactory = _ => baseDefaults.AllowCreateDir
        };

        var configOption = new Option<string?>("--config")
        {
            Description = "Path to a JSON config file"
        };

        var rootCommand = new RootCommand(
            "LiveServer - lightweight HTTP server");

        rootCommand.Arguments.Add(directoryArg);
        rootCommand.Options.Add(portOption);
        rootCommand.Options.Add(hostOption);
        rootCommand.Options.Add(rootOption);
        rootCommand.Options.Add(modeOption);
        rootCommand.Options.Add(openOption);
        rootCommand.Options.Add(browseOption);
        rootCommand.Options.Add(spaOption);
        rootCommand.Options.Add(quietOption);
        rootCommand.Options.Add(noColorOption);
        rootCommand.Options.Add(watchOption);
        rootCommand.Options.Add(watchIgnoreOption);
        rootCommand.Options.Add(watchIncludeOption);
        rootCommand.Options.Add(noCssHotOption);
        rootCommand.Options.Add(allowDownloadOption);
        rootCommand.Options.Add(allowDetailsOption);
        rootCommand.Options.Add(allowUploadOption);
        rootCommand.Options.Add(allowCreateDirOption);
        rootCommand.Options.Add(configOption);
        rootCommand.Options.Add(new Option<bool>("--help") { Description = "Show help" });
        rootCommand.Options.Add(new Option<bool>("--version") { Description = "Show version" });

        var parseResult = rootCommand.Parse(args);

        var directory = parseResult.GetValue(directoryArg);
        var givenRoot = parseResult.GetValue(rootOption);

        if (!string.IsNullOrWhiteSpace(directory)
            && !string.IsNullOrWhiteSpace(givenRoot))
        {
            error = "Cannot specify both a positional directory and --root.";
            return new CliOptions();
        }

        var chosenRoot = !string.IsNullOrWhiteSpace(givenRoot)
            ? givenRoot
            : directory;

        var selectedMode = (parseResult.GetValue(modeOption) ?? baseDefaults.Mode)
            .ToLowerInvariant();
        var mode = selectedMode == "file" ? "files" : selectedMode;

        if (mode != "static" && mode != "files")
        {
            error = "Invalid mode. Use 'static' or 'files'.";
            return new CliOptions();
        }

        var port = parseResult.GetValue(portOption);

        if (port < 1 || port > 65535)
        {
            error = "Port must be between 1 and 65535.";
            return new CliOptions();
        }

        var watch = parseResult.GetValue(watchOption);

        if (watch && mode != "static")
        {
            error = "Live reload (--watch) is supported only in static mode.";
            return new CliOptions();
        }

        var options = new CliOptions
        {
            RootPath = chosenRoot ?? string.Empty,
            Port = port,
            Host = parseResult.GetValue(hostOption) ?? baseDefaults.Host,
            Mode = mode,
            Open = parseResult.GetValue(openOption),
            Browse = parseResult.GetValue(browseOption),
            Spa = parseResult.GetValue(spaOption),
            Quiet = parseResult.GetValue(quietOption),
            NoColor = parseResult.GetValue(noColorOption),
            Watch = watch,
            WatchIgnore = parseResult.GetValue(watchIgnoreOption) ?? string.Empty,
            WatchInclude = parseResult.GetValue(watchIncludeOption) ?? string.Empty,
            CssHotReload = !parseResult.GetValue(noCssHotOption),
            AllowDownload = parseResult.GetValue(allowDownloadOption),
            AllowDetails = parseResult.GetValue(allowDetailsOption),
            AllowUpload = parseResult.GetValue(allowUploadOption),
            AllowCreateDir = parseResult.GetValue(allowCreateDirOption)
        };

        var resolvedRoot = PathResolver.ResolveRoot(options.RootPath);

        if (!Directory.Exists(resolvedRoot))
        {
            error = "Directory does not exist: " + resolvedRoot;
            return options;
        }

        return options;
    }
}
