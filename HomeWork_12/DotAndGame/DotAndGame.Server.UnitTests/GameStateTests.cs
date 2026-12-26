using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotAndGame.Server.UnitTests;

[TestClass]
public class GameStateTests
{
    private readonly GameState game = new();

    [TestMethod]
    public void FirstPlayerGetsColor()
    {
        StringAssert.Matches(game.Join("Alex").Color, new("^#[0-9A-F]{6}$"));
    }

    [TestMethod]
    public void ActivePlayersHaveDifferentColors()
    {
        Assert.AreNotEqual(game.Join("Alex").Color, game.Join("Maria").Color);
    }

    [TestMethod]
    public void ColorStaysTheSameOnEveryMove()
    {
        var alex = game.Join("Alex");
        game.Place(alex.Id, 0, 1);
        game.Join("Maria");
        game.Place(alex.Id, 1, 0);
        Assert.IsTrue(game.Points.All(p => p.Color == alex.Color));
        Assert.AreEqual(alex.Color, game.Players.Single(p => p.Id == alex.Id).Color);
    }

    [TestMethod]
    public void OwnerIsIdentifiedByIdEvenForEqualNames()
    {
        var a = game.Join("Alex");
        var b = game.Join("Alex");
        var point = game.Place(b.Id, .2f, .4f);
        Assert.AreEqual(b.Id, point.PlayerId);
        Assert.AreNotEqual(a.Id, point.PlayerId);
        Assert.AreEqual(b.Color, point.Color);
    }

    [TestMethod]
    public void DepartedPlayersPointsKeepTheirColor()
    {
        var alex = game.Join("Alex");
        game.Join("Maria");
        var point = game.Place(alex.Id, .2f, .4f);
        game.Leave(alex.Id);
        Assert.AreEqual(point, game.Points.Single());
        Assert.AreEqual("Maria", game.Players.Single().Name);
    }

    [TestMethod]
    public void PointsSurviveWhileAnyPlayerRemains()
    {
        var a = game.Join("Alex");
        var b = game.Join("Maria");
        game.Join("Ivan");
        game.Place(a.Id, 0, 0);
        game.Place(b.Id, 1, 1);
        game.Leave(a.Id);
        game.Leave(b.Id);
        game.Join("Kate");
        Assert.AreEqual(2, game.Points.Length);
    }

    [TestMethod]
    public void LastDepartureClearsBoard()
    {
        var a = game.Join("Alex");
        game.Place(a.Id, 0, 0);
        game.Leave(a.Id);
        Assert.AreEqual(0, game.Points.Length);
        Assert.AreEqual(0, game.Players.Length);
    }

    [TestMethod]
    public void NewSessionStartsEmptyWithResetPalette()
    {
        var a = game.Join("Alex");
        game.Place(a.Id, 1, 1);
        game.Leave(a.Id);
        var b = game.Join("Ivan");
        Assert.AreEqual(a.Color, b.Color);
        Assert.AreNotEqual(a.Id, b.Id);
        Assert.AreEqual(0, game.Points.Length);
    }

    [TestMethod]
    public void InvalidCoordinatesAreRejected()
    {
        var a = game.Join("Alex");
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => game.Place(a.Id, -1, 0));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => game.Place(a.Id, 0, 1.01f));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => game.Place(a.Id, float.NaN, 0));
        Assert.AreEqual(0, game.Points.Length);
    }

    [TestMethod]
    public void FormerPlayerCannotPlacePoints()
    {
        var a = game.Join("Alex");
        game.Join("Maria");
        game.Leave(a.Id);
        Assert.ThrowsException<InvalidOperationException>(() => game.Place(a.Id, 0, 0));
    }

    [TestMethod]
    public void PaletteHasNoDuplicatesAndReleasedSlotIsReusable()
    {
        for (int i = 0; i < 8; i++) game.Join($"Player {i}");
        Assert.ThrowsException<InvalidOperationException>(() => game.Join("Ninth"));
        game.Leave(game.Players[3].Id);
        game.Join("Ivan");
        Assert.AreEqual(8, game.Players.Select(p => p.Color).Distinct().Count());
    }
}
