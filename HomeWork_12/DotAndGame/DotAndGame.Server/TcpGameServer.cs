using System.Net;
using System.Net.Sockets;
using DotAndGame.Shared;

namespace DotAndGame.Server;

internal sealed class TcpGameServer
{
    private readonly object gate = new();
    private readonly GameState state = new();
    private readonly Dictionary<ClientHandler, Player> clients = [];

    public async Task RunAsync()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 8888);
        listener.Start();
        Console.WriteLine("Точка · 127.0.0.1:8888");
        while (true)
        {
            var socket = await listener.AcceptTcpClientAsync();
            _ = new ClientHandler(socket, this).RunAsync();
        }
    }

    public void Join(ClientHandler client, string name)
    {
        lock (gate)
        {
            var player = state.Join(name);
            var roster = state.Players;
            // Снимок всегда стоит в очереди раньше последующих игровых событий.
            client.Enqueue(new("GameState", PlayerId: player.Id, Players: roster, Points: state.Points));
            Broadcast(new("Players", Players: roster));
            clients.Add(client, player);
        }
    }

    public void Place(ClientHandler client, float x, float y)
    {
        lock (gate)
        {
            var point = state.Place(clients[client].Id, x, y);
            Broadcast(new("PointAdded", PlayerId: point.PlayerId, X: x, Y: y, Color: point.Color));
        }
    }

    public void Leave(ClientHandler client)
    {
        lock (gate)
        {
            if (!clients.Remove(client, out var player)) return;
            state.Leave(player.Id);
            Broadcast(new("Players", Players: state.Players));
        }
    }

    private void Broadcast(GameMessage message)
    {
        foreach (var client in clients.Keys) client.Enqueue(message);
    }
}
