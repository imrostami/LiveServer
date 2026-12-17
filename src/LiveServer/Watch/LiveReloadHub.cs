using System.Collections.Concurrent;
using System.Text;

namespace LiveServer.Watch;

public sealed class LiveReloadHub
{
    private readonly ConcurrentDictionary<string, HttpResponse> _clients = new();

    public int ClientCount => _clients.Count;

    public void Add(string id, HttpResponse response)
    {
        _clients[id] = response;
    }

    public void Remove(string id)
    {
        _clients.TryRemove(id, out _);
    }

    public async Task BroadcastAsync(
        string eventType,
        string data,
        CancellationToken cancellationToken)
    {
        var payload = "event: " + eventType
            + "\ndata: " + data
            + "\n\n";
        var bytes = Encoding.UTF8.GetBytes(payload);

        foreach (var client in _clients.ToArray())
        {
            try
            {
                await client.Value.Body.WriteAsync(bytes, cancellationToken);
                await client.Value.Body.FlushAsync(cancellationToken);
            }
            catch
            {
                _clients.TryRemove(client.Key, out _);
            }
        }
    }
}
