using System.Text.Json.Serialization;

namespace LiveServer.Config;

public sealed class LiveServerConfig
{
    [JsonPropertyName("version")]
    public string? Version { get; set; }

    [JsonPropertyName("rootPath")]
    public string? RootPath { get; set; }

    [JsonPropertyName("port")]
    public int? Port { get; set; }

    [JsonPropertyName("host")]
    public string? Host { get; set; }

    [JsonPropertyName("mode")]
    public string? Mode { get; set; }

    [JsonPropertyName("open")]
    public bool? Open { get; set; }

    [JsonPropertyName("browse")]
    public bool? Browse { get; set; }

    [JsonPropertyName("spa")]
    public bool? Spa { get; set; }

    [JsonPropertyName("quiet")]
    public bool? Quiet { get; set; }

    [JsonPropertyName("noColor")]
    public bool? NoColor { get; set; }

    [JsonPropertyName("watch")]
    public bool? Watch { get; set; }

    [JsonPropertyName("watchIgnore")]
    public string? WatchIgnore { get; set; }

    [JsonPropertyName("watchInclude")]
    public string? WatchInclude { get; set; }

    [JsonPropertyName("cssHotReload")]
    public bool? CssHotReload { get; set; }

    [JsonPropertyName("allowDownload")]
    public bool? AllowDownload { get; set; }

    [JsonPropertyName("allowDetails")]
    public bool? AllowDetails { get; set; }

    [JsonPropertyName("allowUpload")]
    public bool? AllowUpload { get; set; }

    [JsonPropertyName("allowCreateDir")]
    public bool? AllowCreateDir { get; set; }
}
