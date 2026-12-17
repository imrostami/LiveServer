namespace LiveServer.Cli;

public sealed record CliOptions
{
    public string RootPath { get; init; } = string.Empty;
    public int Port { get; init; } = 8080;
    public string Host { get; init; } = "localhost";
    public string Mode { get; init; } = "static";
    public bool Open { get; init; }
    public bool Browse { get; init; }
    public bool Spa { get; init; }
    public bool Quiet { get; init; }
    public bool NoColor { get; init; }
    public bool Watch { get; init; }
    public string WatchIgnore { get; init; } =
        ".git,.vs,.idea,node_modules,bin,obj,dist-cache,coverage";
    public string WatchInclude { get; init; } =
        "*.html,*.css,*.js,*.png,*.jpg,*.jpeg,*.gif,*.svg,*.webp,*.ico,*.woff,*.woff2,*.ttf,*.json,*.map";
    public bool CssHotReload { get; init; } = true;
    public bool AllowDownload { get; init; } = true;
    public bool AllowDetails { get; init; } = true;
    public bool AllowUpload { get; init; } = false;
    public bool AllowCreateDir { get; init; } = true;
    public bool Help { get; init; }
    public bool Version { get; init; }
}
