using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Mechanics;
using Kaca.Core.Random;

namespace Kaca.Tests;

public sealed class IceTilesTests
{
    private static LevelDefinition IceLevel(int applesToWin = 5, EdgeBehavior edge = EdgeBehavior.Solid, int width = 12, int height = 12)
    {
        return TestLevels.Definition(
            number: 6,
            width: width,
            height: height,
            applesToWin: applesToWin,
            edge: edge,
            mechanics: new MechanicSet(RockCount: 0, IceBlockCount: 1));
    }

    private static (GameEngine Engine, GameState State) EngineWith(
        LevelDefinition definition,
        Position[] snake,
        Position? apple,
        Position[] ice,
        Direction direction = Direction.Right,
        int applesEaten = 0,
        Position[]? rocks = null,
        int tick = 0)
    {
        var layout = TestLevels.BuildLayout(startSnake: snake, ice: ice, rocks: rocks);
        var state = TestLevels.State(
            definition,
            layout,
            apple: apple,
            direction: direction,
            snake: snake,
            applesEaten: applesEaten,
            tick: tick);
        var engine = new GameEngine(definition, layout, new SeededRandomSource(5));
        engine.Reset(state);
        return (engine, state);
    }

    [Fact]
    public void Ice_DvaKoraka_VEnemTicku()
    {
        var definition = IceLevel();
        var (engine, _) = EngineWith(
            definition,
            [new Position(5, 5), new Position(4, 5), new Position(3, 5)],
            apple: new Position(10, 10),
            ice: [new Position(5, 5)]);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.Playing, result.Snapshot.Phase);
        Assert.Equal(new Position(7, 5), result.Snapshot.Head);
        Assert.Equal(3, result.Snapshot.Snake.Length);
        Assert.Equal(
            new[] { new Position(7, 5), new Position(6, 5), new Position(5, 5) },
            result.Snapshot.Snake.ToArray());
        Assert.Equal(1, result.Snapshot.Tick);
        Assert.True(IceTiles.ShouldSlide(engine.Snapshot.Layout, new Position(5, 5)));
        Assert.False(IceTiles.ShouldSlide(engine.Snapshot.Layout, new Position(6, 5)));
    }

    [Fact]
    public void Ice_DrugiKorakUporabiNovoSmerIzVnosa()
    {
        var definition = IceLevel();
        var (engine, _) = EngineWith(
            definition,
            [new Position(5, 5), new Position(4, 5), new Position(3, 5)],
            apple: new Position(10, 10),
            ice: [new Position(5, 5)]);

        var result = engine.Step(GameInput.TurnTo(Direction.Up));

        Assert.Equal(new Position(5, 3), result.Snapshot.Head);
    }

    [Fact]
    public void Ice_ZacetekNaNavadnemPolju_LeEnKorak_TudiCeJeSosedLed()
    {
        var definition = IceLevel();
        var (engine, _) = EngineWith(
            definition,
            [new Position(5, 5), new Position(4, 5), new Position(3, 5)],
            apple: new Position(10, 10),
            ice: [new Position(6, 5)]);

        var result = engine.Step(GameInput.None);

        Assert.Equal(new Position(6, 5), result.Snapshot.Head);
        Assert.Equal(3, result.Snapshot.Snake.Length);
    }

    [Fact]
    public void Ice_PrviKorakPojéZadnjeJabolko_StopnjaTakojDokoncana_BrezDrugegaKoraka()
    {
        var definition = IceLevel(applesToWin: 1);
        var (engine, _) = EngineWith(
            definition,
            [new Position(5, 5), new Position(4, 5), new Position(3, 5)],
            apple: new Position(6, 5),
            ice: [new Position(5, 5)],
            rocks: [new Position(7, 5)]);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.LevelCompleted, result.Snapshot.Phase);
        Assert.NotEqual(GamePhase.GameOver, result.Snapshot.Phase);
        Assert.Equal(new Position(6, 5), result.Snapshot.Head);
        Assert.Equal(4, result.Snapshot.Snake.Length);
        Assert.Equal(1, result.Snapshot.Tick);
        Assert.Null(result.Snapshot.Apple);
        Assert.Equal(1, result.Snapshot.ApplesEaten);
        Assert.Equal(10 * 6 + 50 * 6, result.Snapshot.Score);

        var next = engine.Step(GameInput.None);
        Assert.Equal(1, next.Snapshot.Tick);
        Assert.Equal(new Position(6, 5), next.Snapshot.Head);
    }

    [Fact]
    public void Ice_PrviKorakPojéJabolko_DrugiKorakUporabiNovoDolzino()
    {
        var definition = IceLevel(applesToWin: 2);
        var (engine, _) = EngineWith(
            definition,
            [new Position(5, 5), new Position(4, 5), new Position(3, 5)],
            apple: new Position(6, 5),
            ice: [new Position(5, 5)]);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.Playing, result.Snapshot.Phase);
        Assert.Equal(new Position(7, 5), result.Snapshot.Head);
        Assert.Equal(4, result.Snapshot.Snake.Length);
        Assert.Equal(1, result.Snapshot.ApplesEaten);
        Assert.Equal(60, result.Snapshot.Score);
        Assert.Equal(
            new[] { new Position(7, 5), new Position(6, 5), new Position(5, 5), new Position(4, 5) },
            result.Snapshot.Snake.ToArray());
    }

    [Fact]
    public void Ice_SmrtNaDrugemKoraku_Skala_GlavaNaPrvemPolju()
    {
        var definition = IceLevel();
        var (engine, _) = EngineWith(
            definition,
            [new Position(5, 5), new Position(4, 5), new Position(3, 5)],
            apple: new Position(10, 10),
            ice: [new Position(5, 5)],
            rocks: [new Position(7, 5)]);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.GameOver, result.Snapshot.Phase);
        Assert.Equal(DeathCause.Rock, result.Snapshot.DeathCause);
        Assert.Equal(new Position(6, 5), result.Snapshot.Head);
        Assert.Equal(
            new[] { new Position(6, 5), new Position(5, 5), new Position(4, 5) },
            result.Snapshot.Snake.ToArray());
        var died = Assert.Single(result.Events.OfType<SnakeDied>());
        Assert.Equal(DeathCause.Rock, died.Cause);
    }

    [Fact]
    public void Ice_SmrtNaDrugemKoraku_Rob()
    {
        var definition = IceLevel(width: 10, height: 10);
        var (engine, _) = EngineWith(
            definition,
            [new Position(8, 5), new Position(7, 5), new Position(6, 5)],
            apple: new Position(0, 0),
            ice: [new Position(8, 5)]);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.GameOver, result.Snapshot.Phase);
        Assert.Equal(DeathCause.Wall, result.Snapshot.DeathCause);
        Assert.Equal(new Position(9, 5), result.Snapshot.Head);
    }

    [Fact]
    public void Ice_SmrtNaDrugemKoraku_LastnoTelo()
    {
        var definition = IceLevel(width: 10, height: 10);
        Position[] snake =
        [
            new(5, 5),
            new(4, 5),
            new(4, 6),
            new(4, 7),
            new(5, 7),
            new(6, 7),
            new(6, 6),
        ];
        var (engine, _) = EngineWith(
            definition,
            snake,
            apple: new Position(0, 0),
            ice: [new Position(5, 5)],
            direction: Direction.Down);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.GameOver, result.Snapshot.Phase);
        Assert.Equal(DeathCause.Self, result.Snapshot.DeathCause);
        Assert.Equal(new Position(5, 6), result.Snapshot.Head);
        Assert.Equal(7, result.Snapshot.Snake.Length);
    }

    [Fact]
    public void Ice_BrezBlokadeLed_DrugiKorakSeNeIzvede()
    {
        var definition = IceLevel(applesToWin: 1);
        var (engine, _) = EngineWith(
            definition,
            [new Position(5, 5), new Position(4, 5), new Position(3, 5)],
            apple: new Position(6, 5),
            ice: [new Position(5, 5)]);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.LevelCompleted, result.Snapshot.Phase);
        Assert.Equal(new Position(6, 5), result.Snapshot.Head);
    }
}
