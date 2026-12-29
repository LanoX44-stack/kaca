using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Mechanics;
using Kaca.Core.Random;

namespace Kaca.Tests;

public sealed class PortalsTests
{
    private static LevelDefinition PortalLevel(int width = 12, int height = 12, int applesToWin = 5)
    {
        return TestLevels.Definition(
            number: 4,
            width: width,
            height: height,
            applesToWin: applesToWin,
            edge: EdgeBehavior.Solid,
            mechanics: new MechanicSet(RockCount: 0, PortalPairs: 1, Fog: false, IceBlockCount: 0, FireVentCount: 0, GuardLoopCount: 0, Dragon: false));
    }

    private static (GameEngine Engine, GameState State) EngineWith(
        Position[] snake,
        Position apple,
        PortalPair[] portals,
        Direction direction = Direction.Right,
        int tick = 0,
        int width = 12,
        int height = 12,
        int applesToWin = 5)
    {
        var definition = PortalLevel(width, height, applesToWin);
        var layout = TestLevels.BuildLayout(startSnake: snake, portals: portals);
        var state = TestLevels.State(definition, layout, apple: apple, direction: direction, snake: snake, tick: tick);
        var engine = new GameEngine(definition, layout, new SeededRandomSource(1));
        engine.Reset(state);
        return (engine, state);
    }

    [Fact]
    public void Portal_Teleport_SameStep_NoRetrigger()
    {
        var portals = new[] { new PortalPair('A', new Position(2, 2), new Position(8, 8)) };
        var (engine, _) = EngineWith(
            [new Position(1, 2), new Position(1, 1), new Position(1, 0)],
            apple: new Position(10, 10),
            portals);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.Playing, result.Snapshot.Phase);
        Assert.Equal(new Position(8, 8), result.Snapshot.Head);
        Assert.Equal(3, result.Snapshot.Snake.Length);
        // Telo sledi po običajnih korakih in se ne teleportira: drugi segment je stari položaj glave.
        Assert.Equal(new Position(1, 2), result.Snapshot.Snake[1]);
        Assert.Equal(new Position(1, 1), result.Snapshot.Snake[2]);
        // V istem ticku ni še enega premika.
        Assert.Equal(8, result.Snapshot.Head.X);
        Assert.Equal(1, result.Snapshot.Tick);
    }

    [Fact]
    public void Portal_PartnerBlocked_GameOver_PortalBlocked()
    {
        var portals = new[] { new PortalPair('A', new Position(2, 2), new Position(8, 8)) };
        var (engine, _) = EngineWith(
            [new Position(1, 2), new Position(8, 8), new Position(7, 8)],
            apple: new Position(10, 10),
            portals);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.GameOver, result.Snapshot.Phase);
        Assert.Equal(DeathCause.PortalBlocked, result.Snapshot.DeathCause);
        Assert.Equal(new Position(2, 2), result.Snapshot.Head);
        var died = Assert.Single(result.Events.OfType<SnakeDied>());
        Assert.Equal(DeathCause.PortalBlocked, died.Cause);
    }

    [Fact]
    public void Portal_PartnerIsVacatingTail_Allowed()
    {
        var portals = new[] { new PortalPair('A', new Position(2, 2), new Position(8, 8)) };
        var (engine, _) = EngineWith(
            [new Position(1, 2), new Position(1, 1), new Position(8, 8)],
            apple: new Position(10, 10),
            portals);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.Playing, result.Snapshot.Phase);
        Assert.Equal(new Position(8, 8), result.Snapshot.Head);
        Assert.Equal(3, result.Snapshot.Snake.Length);
        Assert.Equal(new Position(1, 2), result.Snapshot.Snake[1]);
        Assert.Equal(new Position(1, 1), result.Snapshot.Snake[2]);
    }

    [Fact]
    public void Portal_ExitNextTick_ContinuesCurrentDirection()
    {
        var portals = new[] { new PortalPair('A', new Position(2, 2), new Position(8, 8)) };
        var (engine, _) = EngineWith(
            [new Position(1, 2), new Position(1, 1), new Position(1, 0)],
            apple: new Position(10, 10),
            portals);

        var first = engine.Step(GameInput.None);
        Assert.Equal(new Position(8, 8), first.Snapshot.Head);

        var second = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.Playing, second.Snapshot.Phase);
        Assert.Equal(new Position(9, 8), second.Snapshot.Head);
        Assert.Equal(new Position(8, 8), second.Snapshot.Snake[1]);
    }

    [Fact]
    public void Portal_ExitBlockedNextTick_DiesAsNormal()
    {
        var portals = new[] { new PortalPair('A', new Position(2, 2), new Position(8, 8)) };
        var definition = PortalLevel();
        var layout = TestLevels.BuildLayout(
            startSnake: [new Position(1, 2), new Position(1, 1), new Position(1, 0)],
            portals: portals,
            rocks: [new Position(9, 8)]);
        var state = TestLevels.State(definition, layout, apple: new Position(10, 10));
        var engine = new GameEngine(definition, layout, new SeededRandomSource(1));
        engine.Reset(state);

        var first = engine.Step(GameInput.None);
        Assert.Equal(new Position(8, 8), first.Snapshot.Head);
        Assert.Equal(GamePhase.Playing, first.Snapshot.Phase);

        var second = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.GameOver, second.Snapshot.Phase);
        Assert.Equal(DeathCause.Rock, second.Snapshot.DeathCause);
        Assert.Equal(new Position(8, 8), second.Snapshot.Head);
    }

    [Fact]
    public void Portal_TurnIsAllowedWhileWaitingOnPartnerPortal()
    {
        var portals = new[] { new PortalPair('A', new Position(2, 2), new Position(8, 8)) };
        var (engine, _) = EngineWith(
            [new Position(1, 2), new Position(1, 1), new Position(1, 0)],
            apple: new Position(10, 10),
            portals);

        engine.Step(GameInput.None);
        var result = engine.Step(GameInput.TurnTo(Direction.Up));

        Assert.Equal(new Position(8, 7), result.Snapshot.Head);
    }

    [Fact]
    public void Portal_IsTriggeredOnlyOncePerStep_EvenIfPartnerIsAlsoPortal()
    {
        var portals = new[]
        {
            new PortalPair('A', new Position(2, 2), new Position(8, 8)),
            new PortalPair('B', new Position(8, 8), new Position(10, 10)),
        };
        var layout = TestLevels.BuildLayout(portals: portals);
        var snake = new[] { new Position(2, 2), new Position(1, 1), new Position(1, 0) };

        var result = Portals.ResolveMove(layout, new Position(2, 2), snake);

        Assert.False(result.Blocked);
        Assert.True(result.Teleported);
        Assert.Equal(new Position(8, 8), result.FinalHead);
    }

    [Fact]
    public void ResolveMove_BrezPortala_VrneIstoPolje()
    {
        var layout = TestLevels.BuildLayout(portals: [new PortalPair('A', new Position(2, 2), new Position(8, 8))]);
        var snake = new[] { new Position(5, 5), new Position(4, 5), new Position(3, 5) };

        var result = Portals.ResolveMove(layout, new Position(5, 5), snake);

        Assert.False(result.Blocked);
        Assert.False(result.Teleported);
        Assert.Equal(new Position(5, 5), result.FinalHead);
        Assert.Null(Portals.FindPair(layout, new Position(5, 5)));
    }

    [Fact]
    public void Portal_DvePovezavi_LočeniPoOznaki()
    {
        var layout = TestLevels.BuildLayout(portals:
        [
            new PortalPair('A', new Position(2, 2), new Position(8, 8)),
            new PortalPair('B', new Position(3, 3), new Position(9, 9)),
        ]);

        var snake = new[] { new Position(3, 3), new Position(0, 0), new Position(0, 1) };
        var result = Portals.ResolveMove(layout, new Position(3, 3), snake);

        Assert.True(result.Teleported);
        Assert.Equal(new Position(9, 9), result.FinalHead);
    }
}
