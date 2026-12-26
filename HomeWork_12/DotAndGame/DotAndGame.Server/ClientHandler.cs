using System.Net.Sockets;
using System.Text.Json;
using System.Threading.Channels;
using DotAndGame.Shared;

namespace DotAndGame.Server;

internal sealed class ClientHandler(TcpClient socket, TcpGameServer server)
{
    private readonly Channel<GameMessage> outgoing = Channel.CreateBounded<GameMessage>(512);

    public void Enqueue(GameMessage message)
    {
        if (!outgoing.Writer.TryWrite(message)) socket.Dispose();
    }

    public async Task RunAsync()
    {
        using var connection = socket;
        using var stream = socket.GetStream();
        using var reader = new StreamReader(stream, leaveOpen: true);
        var sending = SendAsync(stream);
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var first = await reader.ReadLineAsync(timeout.Token);
            if (first == null) return;
            if (JsonSerializer.Deserialize<GameMessage>(first) is not { Type: "Join", Name: string name })
                throw new ArgumentException("Сначала отправьте имя игрока.");
            server.Join(this, name);
            while (await reader.ReadLineAsync() is string line)
            {
                var request = JsonSerializer.Deserialize<GameMessage>(line);
                if (request is { Type: "PlacePoint", X: float x, Y: float y })
                {
                    // Идентификатор и цвет из запроса игнорируются.
                    if (x is >= 0 and <= 1 && y is >= 0 and <= 1)
                        server.Place(this, x, y);
                }
            }
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or JsonException)
        {
            Enqueue(new("Error", Error: e is JsonException ? "Ошибка формата JSON." : e.Message));
        }
        catch (Exception e) when (e is IOException or SocketException or OperationCanceledException)
        {
            Console.WriteLine(e.Message);
        }
        finally
        {
            server.Leave(this);
            outgoing.Writer.TryComplete();
            await sending;
        }
    }

    private async Task SendAsync(NetworkStream stream)
    {
        try
        {
            using var writer = new StreamWriter(stream, leaveOpen: true) { AutoFlush = true };
            await foreach (var message in outgoing.Reader.ReadAllAsync())
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                await writer.WriteLineAsync(JsonSerializer.Serialize(message).AsMemory(), timeout.Token);
            }
        }
        catch (Exception e) when (e is IOException or SocketException or ObjectDisposedException or OperationCanceledException)
        {
            socket.Dispose();
        }
    }
}
