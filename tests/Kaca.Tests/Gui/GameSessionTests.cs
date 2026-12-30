using Kaca.Core.Game;
using Kaca.Core.Skins;
using Kaca.Gui;

namespace Kaca.Tests.Gui;

public sealed class GameSessionTests
{
    private static SkinDefinition StartingSkin => SkinCatalog.GetById(SkinCatalog.StartingSkinId);

    [Fact]
    public void Advance_PoHitrostiStopnje_PremakneKacoZaEnKorak()
    {
        var session = new GameSession(level: 1, seed: 7, StartingSkin, bestScore: null);
        var startHead = session.Snapshot.Head;

        session.Advance(0.24, out var completedBefore);
        Assert.False(completedBefore);
        Assert.Equal(0, session.Snapshot.Tick);
        Assert.Equal(startHead, session.Snapshot.Head);

        session.Advance(0.02, out var completedAfter);
        Assert.False(completedAfter);
        Assert.Equal(1, session.Snapshot.Tick);
        Assert.NotEqual(startHead, session.Snapshot.Head);
    }

    [Fact]
    public void TryQueueDirection_ZavrneObratInSprejmeNajvecDveSmeri()
    {
        var session = new GameSession(level: 1, seed: 7, StartingSkin, bestScore: null);

        Assert.False(session.TryQueueDirection(Direction.Left));
        Assert.True(session.TryQueueDirection(Direction.Up));
        Assert.False(session.TryQueueDirection(Direction.Up));
        Assert.True(session.TryQueueDirection(Direction.Left));
        Assert.False(session.TryQueueDirection(Direction.Down));
    }

    [Fact]
    public void TogglePause_UstaviCasInObNovitviNadaljuje()
    {
        var session = new GameSession(level: 1, seed: 7, StartingSkin, bestScore: null);
        session.TogglePause();
        Assert.True(session.Paused);

        session.Advance(2.0, out _);
        Assert.Equal(0, session.Snapshot.Tick);
        Assert.False(session.TryQueueDirection(Direction.Up));

        session.TogglePause();
        Assert.False(session.Paused);
        session.Advance(0.25, out _);
        Assert.Equal(1, session.Snapshot.Tick);
    }

    [Fact]
    public void Restart_PoPavzi_VrneIstiZacetek()
    {
        var session = new GameSession(level: 1, seed: 7, StartingSkin, bestScore: null);
        var initialSnake = session.Snapshot.Snake;
        session.Advance(0.25, out _);
        session.Advance(0.25, out _);
        Assert.Equal(2, session.Snapshot.Tick);

        session.Restart();
        Assert.Equal(2, session.Snapshot.Tick);

        session.TogglePause();
        session.Restart();
        Assert.False(session.Paused);
        Assert.Equal(0, session.Snapshot.Tick);
        Assert.True(initialSnake.SequenceEqual(session.Snapshot.Snake));
    }

    [Fact]
    public void TickInterval_UstrezaHitrostiStopnje()
    {
        var session = new GameSession(level: 7, seed: 1, StartingSkin, bestScore: null);
        Assert.Equal(0.1, session.TickInterval, precision: 9);
        Assert.Equal(0, session.Snapshot.Tick);
    }
}
