using DotAndGame.Services;
using System.Text;

Console.InputEncoding = Console.OutputEncoding = new UTF8Encoding(false);
Console.WriteLine("Введите имя (до 32 символов)");
string? name;
do
{
    name = Console.ReadLine()?.Trim();
    if (name == null) return;
} while (name.Length is 0 or > 32);

using var client = new TcpChatClient();
try
{
    await client.ConnectAsync(name);
    Console.WriteLine("Для выхода введите /exit");
    var receiving = ReceiveAsync();
    while (true)
    {
        var input = Task.Run(Console.ReadLine);
        if (await Task.WhenAny(receiving, input) == receiving)
        {
            await receiving;
            Console.WriteLine("Соединение с сервером потеряно.");
            break;
        }
        var line = await input;
        if (line is null or "/exit") break;
        if (line.Length > 2000) Console.WriteLine("Максимум 2000 символов.");
        else if (!string.IsNullOrWhiteSpace(line)) await client.SendAsync(line);
    }

    async Task ReceiveAsync()
    {
        await foreach (var line in client.ReadAsync()) Console.WriteLine(line);
    }
}
catch (Exception ex) { Console.Error.WriteLine($"Ошибка связи: {ex.Message}"); }
