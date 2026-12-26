using DotAndGame.Shared;

namespace DotAndGame.Server;

// Все операции с состоянием выполняются сервером под общей блокировкой.
public sealed class GameState
{
    private static readonly string[] Palette =
        ["#007F79", "#E05436", "#6351CF", "#2877D3", "#BF367E", "#BA7700", "#4C872C", "#753E27"];
    private readonly Dictionary<string, Player> players = [];
    private readonly List<GamePoint> points = [];
    private int nextColor;

    public Player[] Players => players.Values.ToArray();
    public GamePoint[] Points => points.ToArray();

    public Player Join(string name)
    {
        name = name.Trim();
        if (name.Length is 0 or > 32 || name.Any(char.IsControl))
            throw new ArgumentException("Введите имя длиной от 1 до 32 символов.");
        if (players.Count == Palette.Length)
            throw new InvalidOperationException("Все 8 цветов заняты. Подождите, пока освободится место.");

        string color;
        do
        {
            color = Palette[nextColor];
            nextColor = (nextColor + 1) % Palette.Length;
        } while (players.Values.Any(p => p.Color == color));
        var player = new Player(Guid.NewGuid().ToString("N"), name, color);
        players.Add(player.Id, player);
        return player;
    }

    public GamePoint Place(string id, float x, float y)
    {
        if (!players.TryGetValue(id, out var owner))
            throw new InvalidOperationException("Игрок не подключён.");
        if (x is not (>= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(x));
        if (y is not (>= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(y));
        var point = new GamePoint(x, y, owner.Id, owner.Color);
        points.Add(point);
        return point;
    }

    public void Leave(string id)
    {
        if (players.Remove(id) && players.Count == 0)
        {
            points.Clear();
            nextColor = 0;
        }
    }
}
