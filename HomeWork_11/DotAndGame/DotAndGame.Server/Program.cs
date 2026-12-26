using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;

try { await new ChatServer().RunAsync(); }
catch (SocketException ex) { Console.Error.WriteLine($"Ошибка сервера: {ex.Message}"); }

sealed class ChatServer
{
    private readonly HashSet<Participant> members = [];

    public async Task RunAsync()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 8888);
        listener.Start();
        Console.WriteLine("Сервер запущен на 127.0.0.1:8888");
        while (true)
        {
            var socket = await listener.AcceptTcpClientAsync();
            _ = new Participant(socket, this).RunAsync();
        }
    }

    public void Publish(string text, Participant? joined = null, Participant? left = null)
    {
        // Все участники видят сообщения в одном порядке, включая автора.
        lock (members)
        {
            if (left != null) members.Remove(left);
            if (joined != null) members.Add(joined);
            Console.WriteLine(text);
            foreach (var member in members) member.Enqueue(text);
        }
    }
}

sealed class Participant(TcpClient socket, ChatServer server)
{
    // Медленный получатель не задерживает остальных.
    private readonly Channel<string> queue = Channel.CreateBounded<string>(256);

    public void Enqueue(string text)
    {
        if (!queue.Writer.TryWrite(text)) socket.Dispose();
    }

    public async Task RunAsync()
    {
        string? name = null;
        Task sending = Task.CompletedTask;
        try
        {
            NetworkStream stream = socket.GetStream();
            using var reader = new StreamReader(stream, leaveOpen: true);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var first = (await reader.ReadLineAsync(timeout.Token))?.Trim();
            if (string.IsNullOrEmpty(first) || first.Length > 32) return;
            name = first;
            sending = SendAsync(stream);
            server.Publish($"{name} в чате", joined: this);
            while (await reader.ReadLineAsync() is string line)
                if (!string.IsNullOrWhiteSpace(line) && line.Length <= 2000)
                    server.Publish($"{name}: {line.Trim()}");
        }
        catch (Exception e) when (e is IOException or SocketException or OperationCanceledException or ObjectDisposedException)
        {
            Console.WriteLine($"Клиент отключён: {e.Message}");
        }
        finally
        {
            if (name != null) server.Publish($"{name} покинул(а) чат", left: this);
            queue.Writer.TryComplete();
            socket.Dispose();
            await sending;
        }
    }

    private async Task SendAsync(NetworkStream stream)
    {
        try
        {
            using var writer = new StreamWriter(stream, leaveOpen: true) { AutoFlush = true };
            await foreach (var line in queue.Reader.ReadAllAsync())
                await writer.WriteLineAsync(line);
        }
        catch (Exception e) when (e is IOException or SocketException or ObjectDisposedException)
        {
            socket.Dispose();
        }
    }
}
