namespace DotAndGame.Shared;

public sealed record GameMessage(string Type, string? Name = null, string? PlayerId = null,
    float? X = null, float? Y = null, string? Color = null,
    Player[]? Players = null, GamePoint[]? Points = null, string? Error = null);
