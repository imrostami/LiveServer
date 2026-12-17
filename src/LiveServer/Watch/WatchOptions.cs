namespace LiveServer.Watch;

public sealed class WatchOptions
{
    public string RootPath { get; init; } = string.Empty;
    public string Ignore { get; init; } =
        ".git,.vs,.idea,node_modules,bin,obj,dist-cache,coverage";
    public string Include { get; init; } =
        "*.html,*.css,*.js,*.png,*.jpg,*.jpeg,*.gif,*.svg,*.webp,*.ico,*.woff,*.woff2,*.ttf,*.json,*.map";
    public int DebounceMs { get; init; } = 150;
    public int MaxQueue { get; init; } = 1000;
}
