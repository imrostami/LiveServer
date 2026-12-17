namespace LiveServer.Infrastructure;

public sealed class ServerAddressState
{
    public string Host { get; set; } = "localhost";

    public int Port { get; set; }
}