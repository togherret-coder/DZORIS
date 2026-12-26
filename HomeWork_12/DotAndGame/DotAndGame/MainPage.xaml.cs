
using DotAndGame.Graphics;
using DotAndGame.Services;
using DotAndGame.Shared;

namespace DotAndGame;



public partial class MainPage : ContentPage
{

    private readonly GameFieldDrawable drawing = new();
    private TcpGameClient? current;
    private string? ownId;

    public MainPage()
    {
        InitializeComponent();
        Field.Drawable = drawing;

        Field.SizeChanged += (_, _) => Field.Invalidate();
    }

    private async void Connect(object? sender, EventArgs e)
    {
        if (current != null) return;
        var name = NameBox.Text?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            Status.Text = "Сначала введите имя.";
            return;
        }

        var client = current = new TcpGameClient();
        Join.IsEnabled = NameBox.IsEnabled = false;
        Status.Text = "Подключение…";
        try
        {
            await client.ConnectAsync(name);
            // Продолжение await выполняется в UI-потоке MAUI.
            await foreach (var msg in client.ReadAsync())
            {
                if (client != current) return;
                switch (msg.Type)
                {
                    case "Error":
                        Disconnect(msg.Error ?? "Сервер отклонил подключение.");
                        return;
                    case "GameState":
                        ownId = msg.PlayerId;
                        drawing.Points.Clear();
                        drawing.Points.AddRange(msg.Points ?? []);
                        UpdatePlayers(msg.Players ?? []);
                        Login.IsVisible = false;
                        Game.IsVisible = true;
                        Redraw();
                        break;
                    case "Players":
                        UpdatePlayers(msg.Players ?? []);
                        break;
                    case "PointAdded" when msg is { X: float x, Y: float y, PlayerId: string id, Color: string color }:
                        drawing.Points.Add(new(x, y, id, color));
                        Redraw();
                        break;
                }
            }
            if (current == client) Disconnect("Сервер закрыл соединение.");
        }
        catch (Exception)
        {
            if (current == client) Disconnect(Game.IsVisible ? "Связь с сервером потеряна." :
                "Не удалось подключиться. Проверьте, запущен ли сервер.");
        }
    }

    private void UpdatePlayers(Player[] roster)
    {
        Roster.Children.Clear();
        foreach (var p in roster)
        {
            var row = new Grid { ColumnSpacing = 12 };
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.Add(new BoxView { Color = Color.FromArgb(p.Color), WidthRequest = 16,
                HeightRequest = 16, CornerRadius = 8, VerticalOptions = LayoutOptions.Center });
            row.Add(new Label { Text = p.Id == ownId ? p.Name + " (вы)" : p.Name,
                TextColor = Color.FromArgb("#132E42"), FontSize = 15, LineBreakMode = LineBreakMode.CharacterWrap }, 1);
            Roster.Children.Add(row);
        }
        RosterTitle.Text = $"Игроки · {roster.Length}";
    }

    private void Redraw()
    {
        Counter.Text = $"Точек на поле · {drawing.Points.Count}";
        Field.Invalidate();
    }

    private async void PlacePoint(object? sender, TouchEventArgs e)
    {
        if (current is not { } client || Field.Width <= 0 || Field.Height <= 0 || e.Touches.Length == 0) return;
        var pos = e.Touches[0];
        float x = (float)(pos.X / Field.Width), y = (float)(pos.Y / Field.Height);
        try { await client.SendPointAsync(x, y); }
        catch (Exception)
        {
            if (current == client) Disconnect("Не удалось передать точку. Подключитесь заново.");
        }
    }

    private void Leave(object? sender, EventArgs e) => Disconnect();

    public void Disconnect(string status = "Вы вышли из игры.")
    {
        var previous = current;
        current = null;
        previous?.Dispose();
        Roster.Children.Clear();
        drawing.Points.Clear();
        Game.IsVisible = false;
        Login.IsVisible = true;
        NameBox.IsEnabled = Join.IsEnabled = true;
        Status.Text = status;
    }
}

