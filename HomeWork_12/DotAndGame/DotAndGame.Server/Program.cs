using DotAndGame.Server;
using System.Net.Sockets;

try { await new TcpGameServer().RunAsync(); }
catch (SocketException e) { Console.Error.WriteLine(e.Message); }
