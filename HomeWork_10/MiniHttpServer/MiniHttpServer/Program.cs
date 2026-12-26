using MiniHttpServer.Framework;
using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Services.Authentication;

ServerSettings settings =
    ConfigurationManager.Instance.Settings;

HttpServer server = new HttpServer(new UserSessionService())
{
    Port = settings.Port,
    Path = settings.Path
};

Task serverTask = server.StartAsync();
if (serverTask.IsCompleted) await serverTask;

Console.WriteLine("Введите stop для остановки сервера.");

while (true)
{
    string? command = Console.ReadLine();

    if (command?.Trim().Equals(
        "stop", StringComparison.OrdinalIgnoreCase) == true
        || command == null)
    {
        server.Stop();
        break;
    }

    Console.WriteLine("Неизвестная команда.");
}

await serverTask;

Console.WriteLine("Программа завершена.");
