using System.Text.Json;
using LiveServer.Cli;

namespace LiveServer.Config;

public static class ConfigLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static string? ResolveConfigPath(string[] args)
    {
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--config" && i + 1 < args.Length)
            {
                return args[i + 1];
            }

            if (args[i].StartsWith("--config=", StringComparison.Ordinal))
            {
                return args[i]["--config=".Length..];
            }
        }

        var defaultPath = Path.Combine(Environment.CurrentDirectory, "liveserver.json");
        return File.Exists(defaultPath) ? defaultPath : null;
    }

    public static void WriteDefaultConfig(string path, string version)
    {
        var config = new LiveServerConfig
        {
            Version = version,
            RootPath = "",
            Port = 8080,
            Host = "localhost",
            Mode = "static",
            Open = false,
            Browse = false,
            Spa = false,
            Quiet = false,
            NoColor = false,
            Watch = false,
            WatchIgnore = ".git,.vs,.idea,node_modules,bin,obj,dist-cache,coverage",
            WatchInclude = "*.html,*.css,*.js,*.png,*.jpg,*.jpeg,*.gif,*.svg,*.webp,*.ico,*.woff,*.woff2,*.ttf,*.json,*.map",
            CssHotReload = true,
            AllowDownload = true,
            AllowDetails = true,
            AllowUpload = false,
            AllowCreateDir = true
        };

        var json = JsonSerializer.Serialize(config, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        File.WriteAllText(path, json + Environment.NewLine);
    }

    public static CliOptions LoadDefaults(string? configPath, out string? error)
    {
        error = null;

        if (string.IsNullOrWhiteSpace(configPath))
        {
            return new CliOptions();
        }

        if (!File.Exists(configPath))
        {
            error = "Config file not found: " + configPath;
            return new CliOptions();
        }

        try
        {
            var json = File.ReadAllText(configPath);
            var config = JsonSerializer.Deserialize<LiveServerConfig>(json, JsonOptions);

            if (config is null)
            {
                error = "Invalid config file: " + configPath;
                return new CliOptions();
            }

            return ToOptions(config);
        }
        catch (Exception ex)
        {
            error = "Failed to read config file: " + ex.Message;
            return new CliOptions();
        }
    }

    private static CliOptions ToOptions(LiveServerConfig config)
    {
        var defaults = new CliOptions();

        return defaults with
        {
            RootPath = config.RootPath ?? defaults.RootPath,
            Port = config.Port ?? defaults.Port,
            Host = config.Host ?? defaults.Host,
            Mode = config.Mode ?? defaults.Mode,
            Open = config.Open ?? defaults.Open,
            Browse = config.Browse ?? defaults.Browse,
            Spa = config.Spa ?? defaults.Spa,
            Quiet = config.Quiet ?? defaults.Quiet,
            NoColor = config.NoColor ?? defaults.NoColor,
            Watch = config.Watch ?? defaults.Watch,
            WatchIgnore = config.WatchIgnore ?? defaults.WatchIgnore,
            WatchInclude = config.WatchInclude ?? defaults.WatchInclude,
            CssHotReload = config.CssHotReload ?? defaults.CssHotReload,
            AllowDownload = config.AllowDownload ?? defaults.AllowDownload,
            AllowDetails = config.AllowDetails ?? defaults.AllowDetails,
            AllowUpload = config.AllowUpload ?? defaults.AllowUpload,
            AllowCreateDir = config.AllowCreateDir ?? defaults.AllowCreateDir
        };
    }
}
