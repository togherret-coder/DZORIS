using System.Net.Sockets;
using System.Text.Json;
using DotAndGame.Shared;

namespace DotAndGame.Services;

public sealed class TcpGameClient : IDisposable
{
    private readonly TcpClient socket = new();
    private readonly SemaphoreSlim writeLock = new(1);
    private StreamReader reader = null!;
    private StreamWriter writer = null!;

    public async Task ConnectAsync(string name)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        await socket.ConnectAsync("127.0.0.1", 8888, limit.Token);
        var stream = socket.GetStream();
        reader = new StreamReader(stream);
        writer = new StreamWriter(stream) { AutoFlush = true };
        await writer.WriteLineAsync(JsonSerializer.Serialize(new GameMessage("Join", Name: name)).AsMemory(), limit.Token);
    }

    public async Task SendPointAsync(float x, float y)
    {
        await writeLock.WaitAsync();
        try
        {
            var line = JsonSerializer.Serialize(new GameMessage("PlacePoint", X: x, Y: y));
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            await writer.WriteLineAsync(line.AsMemory(), limit.Token);
        }
        finally { writeLock.Release(); }
    }

    public async IAsyncEnumerable<GameMessage> ReadAsync()
    {
        while (await reader.ReadLineAsync() is string line)
            if (JsonSerializer.Deserialize<GameMessage>(line) is { } message)
                yield return message;
    }

    public void Dispose() => socket.Dispose();
}
