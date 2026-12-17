namespace LiveServer.Services;

public sealed class FileServerSettings
{
    public bool EnableDownload { get; set; } = true;
    public bool EnableDetails { get; set; } = true;
    public bool EnableUpload { get; set; } = false;
    public bool EnableCreateFolder { get; set; } = true;
}
