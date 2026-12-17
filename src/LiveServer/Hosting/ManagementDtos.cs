namespace LiveServer.Hosting;

public sealed record FileFeaturesDto(
    bool Download,
    bool Details,
    bool Upload,
    bool CreateFolder);

public sealed record ServerStatusDto(
    string Mode,
    string Root,
    int Port,
    string Host,
    bool Watch,
    int Clients,
    bool CssHotReload,
    FileFeaturesDto Features);

public sealed record ServerInfoDto(
    string Version,
    string Runtime,
    string Os,
    long UptimeSeconds,
    int Port,
    string Mode,
    string LocalUrl,
    IReadOnlyList<string> NetworkUrls);

public sealed record FileEntryDto(
    string Name,
    string Path,
    bool IsDirectory,
    long Size,
    long Mtime);

public sealed record FileListDto(
    string Path,
    IReadOnlyList<FileEntryDto> Entries);

public sealed record FileUploadDto(
    string Name,
    string Path,
    long Size);

public sealed record FileFolderDto(
    string Name,
    string Path);

public sealed record MetricsSampleDto(
    long Timestamp,
    double CpuPercent,
    double MemoryMb,
    double DownloadBps,
    double UploadBps);
