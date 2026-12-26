using System.Collections.Concurrent;
using MiniHttpServer.Framework.Authentication;

namespace MiniHttpServer.Services.Authentication;

public sealed class UserSessionService(TimeProvider? clock = null) : IUserSessionService
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private readonly ConcurrentDictionary<string, SessionInfo> _sessions = new();
    private sealed record SessionInfo(int UserId, DateTimeOffset ExpiresAt);
    private long _nextCleanup;

    public string CreateSession(int userId)
    {
        var now = _clock.GetUtcNow();
        // Удаляем и те истёкшие сессии, к которым больше не обращаются.
        long next = Interlocked.Read(ref _nextCleanup);
        if (now.UtcTicks >= next &&
            Interlocked.CompareExchange(ref _nextCleanup, now.AddMinutes(1).UtcTicks, next) == next)
        {
            foreach (var entry in _sessions)
                if (entry.Value.ExpiresAt <= now)
                    _sessions.TryRemove(entry.Key, out _);
        }

        string id = Guid.NewGuid().ToString("N");
        if (!_sessions.TryAdd(id, new SessionInfo(userId, now.Add(Lifetime))))
            throw new InvalidOperationException("Не удалось создать сессию.");
        return id;
    }

    public int? GetUserId(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId) || !_sessions.TryGetValue(sessionId, out var session))
            return null;
        if (session.ExpiresAt > _clock.GetUtcNow())
            return session.UserId;
        RemoveSession(sessionId);
        return null;
    }

    public void RemoveSession(string? sessionId)
    {
        if (!string.IsNullOrWhiteSpace(sessionId))
            _sessions.TryRemove(sessionId, out _);
    }
}
