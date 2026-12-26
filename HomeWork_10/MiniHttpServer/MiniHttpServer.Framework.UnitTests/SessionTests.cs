using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniHttpServer.Controllers;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Services.Authentication;

namespace MiniHttpServer.Framework.UnitTests;

[TestClass]
public class SessionTests
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private readonly UserSessionService _sessions = new();

    [TestMethod]
    public void CreatesSession() =>
        Assert.IsTrue(Guid.TryParseExact(_sessions.CreateSession(42), "N", out _));

    [TestMethod]
    public void ReturnsUserForActiveSession()
    {
        string id = _sessions.CreateSession(42);
        Assert.AreEqual(42, _sessions.GetUserId(id));
    }

    [DataTestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" ")]
    [DataRow("unknown")]
    public void MissingOrUnknownIdReturnsNull(string? id)
    {
        Assert.IsNull(_sessions.GetUserId(id));
        _sessions.RemoveSession(id);
    }

    [TestMethod]
    public void ExpiresExactlyAfterThirtyMinutes()
    {
        var clock = new Clock();
        var sessions = new UserSessionService(clock);
        var id = sessions.CreateSession(8);
        clock.Now = clock.Now.AddMinutes(30).AddTicks(-1);
        Assert.AreEqual(8, sessions.GetUserId(id));
        clock.Now = clock.Now.AddTicks(1);
        Assert.IsNull(sessions.GetUserId(id));
        Assert.IsFalse(ProfileAllowed(sessions, id));
    }

    [TestMethod]
    public void RemovalOnlyInvalidatesOneSession()
    {
        var first = _sessions.CreateSession(1);
        var second = _sessions.CreateSession(1);
        _sessions.RemoveSession(first);
        Assert.IsNull(_sessions.GetUserId(first));
        Assert.AreEqual(1, _sessions.GetUserId(second));
    }

    [TestMethod]
    public void ConcurrentIdsAreUnique() =>
        Assert.AreEqual(100, Enumerable.Range(0, 100).AsParallel()
            .Select(_sessions.CreateSession).Distinct().Count());

    private static bool ProfileAllowed(UserSessionService sessions, string? id) =>
        new ControllersHandler(sessions).IsAuthorized(id, typeof(UserController),
            typeof(UserController).GetMethod(nameof(UserController.Profile))!);

    [TestMethod]
    public void PublicMethodAllowsAnonymousAccess() =>
        Assert.IsTrue(new ControllersHandler(_sessions).IsAuthorized(null, typeof(AuthController),
            typeof(AuthController).GetMethod(nameof(AuthController.Login))!));

    [Authorize]
    private class PrivateController { public void Index() { } }

    [TestMethod]
    public void ClassAttributeProtectsUnmarkedMethod()
    {
        var type = typeof(PrivateController);
        var method = type.GetMethod(nameof(PrivateController.Index))!;
        var handler = new ControllersHandler(_sessions);
        Assert.IsFalse(handler.IsAuthorized(null, type, method));
        Assert.IsTrue(handler.IsAuthorized(_sessions.CreateSession(5), type, method));
    }

    [TestMethod]
    public void ProfileAcceptsValidSession() =>
        Assert.IsTrue(ProfileAllowed(_sessions, _sessions.CreateSession(42)));

    [TestMethod]
    public void ProfileRejectsMissingUnknownAndRevokedSessions()
    {
        Assert.IsFalse(ProfileAllowed(_sessions, null));
        Assert.IsFalse(ProfileAllowed(_sessions, "unknown"));
        string id = _sessions.CreateSession(1);
        _sessions.RemoveSession(id);
        Assert.IsFalse(ProfileAllowed(_sessions, id));
    }
}
