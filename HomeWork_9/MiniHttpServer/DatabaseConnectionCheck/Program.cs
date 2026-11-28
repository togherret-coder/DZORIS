
using System.Text.Json;
using MiniHttpServer.Data;

string configPath = Path.GetFullPath(
    "../MiniHttpServer/appsettings.Development.json");

string json = File.ReadAllText(configPath);

using JsonDocument config = JsonDocument.Parse(json);

string connectionString = config.RootElement
    .GetProperty("ConnectionStrings")
    .GetProperty("DefaultConnection")
    .GetString()
    ?? throw new InvalidOperationException(
        "Строка подключения отсутствует.");

var database = new DatabaseConnection(connectionString);

try
{
    bool connected = await database.TestConnectionAsync();

    Console.WriteLine($"Подключение: {connected}");

    int count = await database.GetUsersCountAsync();

    Console.WriteLine($"Количество пользователей: {count}");
}
catch (Exception ex)
{
    Console.WriteLine($"Ошибка: {ex.Message}");
}
