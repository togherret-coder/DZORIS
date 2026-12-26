using System.Net.Sockets;

namespace DotAndGame.Services;

// Один экземпляр обслуживает одно подключение.
public sealed class TcpChatClient : IDisposable
{
    private readonly TcpClient socket = new();
    private StreamReader? reader;
    private StreamWriter? writer;

    public async Task ConnectAsync(string name)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        await socket.ConnectAsync("127.0.0.1", 8888, timeout.Token);
        NetworkStream stream = socket.GetStream();
        reader = new StreamReader(stream);
        writer = new StreamWriter(stream) { AutoFlush = true };
        await SendAsync(name);
    }

    public async Task SendAsync(string text)
    {
        if (writer == null) throw new InvalidOperationException("Нет подключения.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        await writer.WriteLineAsync(text.AsMemory(), timeout.Token);
    }

    public async IAsyncEnumerable<string> ReadAsync()
    {
        if (reader == null) throw new InvalidOperationException("Нет подключения.");
        while (await reader.ReadLineAsync() is string line) yield return line;
    }

    public void Dispose() => socket.Dispose();
}
