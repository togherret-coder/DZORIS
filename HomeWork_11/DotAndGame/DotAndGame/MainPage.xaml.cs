using System.Collections.ObjectModel;
using DotAndGame.Services;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private readonly ObservableCollection<string> messages = [];
    private TcpChatClient? current;

    public MainPage()
    {
        InitializeComponent();
        History.ItemsSource = messages;
    }

    private async void Connect(object? sender, EventArgs e)
    {
        if (current != null) return;
        var name = NameBox.Text?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            Status.Text = "Сначала введите имя.";
            NameBox.Focus();
            return;
        }

        var client = current = new TcpChatClient();
        Join.IsEnabled = NameBox.IsEnabled = false;
        Status.Text = "Подключение…";
        try
        {
            await client.ConnectAsync(name);
            if (client != current) return;
            messages.Clear();
            Identity.Text = $"●  В сети · {name}";
            Login.IsVisible = false;
            Chat.IsVisible = true;
            Draft.Focus();
            // await сохраняет контекст UI для обновления коллекции.
            await foreach (var line in client.ReadAsync())
            {
                if (client != current) return;
                messages.Add(line);
                History.ScrollTo(messages.Count - 1, position: ScrollToPosition.End, animate: false);
            }
            if (client == current) Disconnect("Соединение потеряно. Подключитесь снова.");
        }
        catch (Exception ex)
        {
            if (client == current)
                Disconnect(Chat.IsVisible ? "Связь с сервером потеряна." :
                    $"Не удалось подключиться. Проверьте, запущен ли сервер. {ex.Message}");
        }
    }

    private async void Send(object? sender, EventArgs e)
    {
        var text = Draft.Text?.Trim();
        if (current is not { } client || !Submit.IsEnabled || string.IsNullOrEmpty(text)) return;
        Submit.IsEnabled = false;
        Draft.Text = "";
        try
        {
            await client.SendAsync(text);
            if (current == client) Draft.Focus();
        }
        catch (Exception)
        {
            if (current == client) Disconnect("Не удалось отправить сообщение. Проверьте связь.");
        }
        finally
        {
            if (current == client) Submit.IsEnabled = true;
        }
    }

    private void Leave(object? sender, EventArgs e) => Disconnect();

    public void Disconnect(string status = "Вы вышли из чата.")
    {
        var old = current;
        current = null;
        old?.Dispose();
        Chat.IsVisible = false;
        Draft.Text = "";
        Login.IsVisible = true;
        Submit.IsEnabled = Join.IsEnabled = NameBox.IsEnabled = true;
        Status.Text = status;
    }
}
