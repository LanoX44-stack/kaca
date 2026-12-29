using System.Collections.Immutable;
using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Random;

namespace Kaca.Tests;

public sealed class GameEngineTests
{
    private static GameEngine EngineFor(GameState state, int seed = 7)
    {
        var engine = new GameEngine(state.Definition, state.Layout, new SeededRandomSource(seed));
        engine.Reset(state);
        return engine;
    }

    [Fact]
    public void Step_PovecaTick_InPremakneGlavo()
    {
        var definition = TestLevels.Definition();
        var state = TestLevels.State(definition, apple: new Position(9, 9));
        var engine = EngineFor(state);

        var result = engine.Step(GameInput.None);

        Assert.Equal(1, result.Snapshot.Tick);
        Assert.Equal(new Position(6, 5), result.Snapshot.Head);
        Assert.Equal(3, result.Snapshot.Snake.Length);
        Assert.Equal(GamePhase.Playing, result.Snapshot.Phase);
    }

    [Fact]
    public void Vnos_ZavrneObratInUporabiDveCakajociSmeri()
    {
        var definition = TestLevels.Definition();
        var state = TestLevels.State(definition, apple: new Position(9, 9));
        var engine = EngineFor(state);

        Assert.False(engine.EnqueueTurn(Direction.Left));
        Assert.False(engine.EnqueueTurn(Direction.Right));
        Assert.True(engine.EnqueueTurn(Direction.Up));
        Assert.True(engine.EnqueueTurn(Direction.Left));
        Assert.False(engine.EnqueueTurn(Direction.Down));

        var first = engine.Step(GameInput.None);
        Assert.Equal(new Position(5, 4), first.Snapshot.Head);

        var second = engine.Step(GameInput.None);
        Assert.Equal(new Position(4, 4), second.Snapshot.Head);
    }

    [Fact]
    public void Step_SamZavijeGledeNaVnos()
    {
        var definition = TestLevels.Definition();
        var state = TestLevels.State(definition, apple: new Position(9, 9));
        var engine = EngineFor(state);

        var first = engine.Step(GameInput.TurnTo(Direction.Up));
        Assert.Equal(new Position(5, 4), first.Snapshot.Head);

        var reverse = engine.Step(GameInput.TurnTo(Direction.Down));
        Assert.Equal(new Position(5, 3), reverse.Snapshot.Head);

        var second = engine.Step(GameInput.TurnTo(Direction.Left));
        Assert.Equal(new Position(4, 3), second.Snapshot.Head);
    }

    [Fact]
    public void RepKiSeUmika_JeDovoljenCilj()
    {
        var definition = TestLevels.Definition();
        Position[] snake =
        [
            new(5, 5),
            new(5, 6),
            new(4, 6),
            new(4, 5),
        ];
        var state = TestLevels.State(definition, apple: new Position(9, 9), snake: snake, direction: Direction.Left);
        var engine = EngineFor(state);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.Playing, result.Snapshot.Phase);
        Assert.Equal(new Position(4, 5), result.Snapshot.Head);
        Assert.Equal(4, result.Snapshot.Snake.Length);
    }

    [Fact]
    public void JabolkoNaRepu_KiSeNeUmika_JeTrk()
    {
        var definition = TestLevels.Definition();
        Position[] snake =
        [
            new(5, 5),
            new(5, 6),
            new(4, 6),
            new(4, 5),
        ];
        var state = TestLevels.State(definition, apple: new Position(4, 5), snake: snake, direction: Direction.Left);
        var engine = EngineFor(state);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.GameOver, result.Snapshot.Phase);
        Assert.Equal(DeathCause.Self, result.Snapshot.DeathCause);
        Assert.Equal(new Position(5, 5), result.Snapshot.Head);
    }

    [Fact]
    public void JedenjeJabolka_PovecaDolzino_Točke_InPostaviNovoJabolko()
    {
        var definition = TestLevels.Definition(number: 2);
        var state = TestLevels.State(definition, apple: new Position(6, 5));
        var engine = EngineFor(state, seed: 123);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.Playing, result.Snapshot.Phase);
        Assert.Equal(4, result.Snapshot.Snake.Length);
        Assert.Equal(1, result.Snapshot.ApplesEaten);
        Assert.Equal(20, result.Snapshot.Score);
        Assert.NotNull(result.Snapshot.Apple);
        Assert.NotEqual(new Position(6, 5), result.Snapshot.Apple);
        Assert.Contains(result.Events, e => e is AppleEaten);
        Assert.Contains(result.Events, e => e is FoodSpawned);
        Assert.DoesNotContain(result.Events, e => e is LevelCompleted);
    }

    [Fact]
    public void ZadnjeJabolko_TakojDokoncaStopnjo_ZBonusom()
    {
        var definition = TestLevels.Definition(number: 3, applesToWin: 1);
        var state = TestLevels.State(definition, apple: new Position(6, 5));
        var engine = EngineFor(state);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.LevelCompleted, result.Snapshot.Phase);
        Assert.Equal(1, result.Snapshot.Tick);
        Assert.Equal(10 * 3 + 50 * 3, result.Snapshot.Score);
        Assert.Equal(1, result.Snapshot.ApplesEaten);
        Assert.Null(result.Snapshot.Apple);
        var completed = Assert.Single(result.Events.OfType<LevelCompleted>());
        Assert.Equal(150, completed.Bonus);
        Assert.Equal(180, completed.Score);
        Assert.DoesNotContain(result.Events, e => e is FoodSpawned);

        var after = engine.Step(GameInput.None);
        Assert.Equal(1, after.Snapshot.Tick);
        Assert.Equal(new Position(6, 5), after.Snapshot.Head);
        Assert.Empty(after.Events);
    }

    [Fact]
    public void TrkVSkalo_PovzrociGameOver_BrezPremikaGlave()
    {
        var definition = TestLevels.Definition();
        var layout = new LevelLayout
        {
            Rocks = [new Position(6, 5)],
            StartSnake = [new Position(5, 5), new Position(4, 5), new Position(3, 5)],
        };
        var state = TestLevels.State(definition, layout: layout, apple: new Position(9, 9));
        var engine = EngineFor(state);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.GameOver, result.Snapshot.Phase);
        Assert.Equal(DeathCause.Rock, result.Snapshot.DeathCause);
        Assert.Equal(new Position(5, 5), result.Snapshot.Head);
        Assert.Contains(result.Events, e => e is SnakeDied { Cause: DeathCause.Rock });
    }

    [Fact]
    public void TrkVRob_PriTrdihRobovih_JeSmrt()
    {
        var definition = TestLevels.Definition(edge: EdgeBehavior.Solid);
        var layout = TestLevels.Layout(new Position(9, 5), new Position(8, 5), new Position(7, 5));
        var state = TestLevels.State(definition, layout: layout, apple: new Position(1, 1));
        var engine = EngineFor(state);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.GameOver, result.Snapshot.Phase);
        Assert.Equal(DeathCause.Wall, result.Snapshot.DeathCause);
        Assert.Equal(new Position(9, 5), result.Snapshot.Head);
    }

    [Fact]
    public void RobOvija_GlavaSePojaviNaNaspotniStrani()
    {
        var definition = TestLevels.Definition(edge: EdgeBehavior.Wrap);
        var layout = TestLevels.Layout(new Position(9, 5), new Position(8, 5), new Position(7, 5));
        var state = TestLevels.State(definition, layout: layout, apple: new Position(1, 1));
        var engine = EngineFor(state);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.Playing, result.Snapshot.Phase);
        Assert.Equal(new Position(0, 5), result.Snapshot.Head);
    }

    [Fact]
    public void TrkVLastnoTelo_JeSmrt()
    {
        var definition = TestLevels.Definition();
        Position[] snake =
        [
            new(5, 5),
            new(5, 6),
            new(4, 6),
            new(4, 5),
            new(4, 4),
        ];
        var state = TestLevels.State(
            definition,
            apple: new Position(9, 9),
            snake: snake,
            direction: Direction.Down);
        var engine = EngineFor(state);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.GameOver, result.Snapshot.Phase);
        Assert.Equal(DeathCause.Self, result.Snapshot.DeathCause);
        Assert.Equal(new Position(5, 5), result.Snapshot.Head);
    }

    [Fact]
    public void IstiScenarij_JePo200KorakihEnak()
    {
        var definition = TestLevels.Definition(width: 12, height: 12, edge: EdgeBehavior.Wrap, applesToWin: 50);
        var layout = TestLevels.Layout(new Position(6, 6), new Position(5, 6), new Position(4, 6));
        var inputs = new[]
        {
            GameInput.None,
            GameInput.TurnTo(Direction.Up),
            GameInput.None,
            GameInput.TurnTo(Direction.Left),
            GameInput.None,
            GameInput.TurnTo(Direction.Down),
            GameInput.None,
            GameInput.TurnTo(Direction.Right),
        };

        var first = new GameEngine(definition, layout, new SeededRandomSource(42));
        var second = new GameEngine(definition, layout, new SeededRandomSource(42));

        for (var i = 0; i < 200; i++)
        {
            var input = inputs[i % inputs.Length];
            var firstResult = first.Step(input);
            var secondResult = second.Step(input);
            Assert.Equal(firstResult.Snapshot, secondResult.Snapshot);
            Assert.Equal(firstResult.Events, secondResult.Events);
        }
    }

    [Fact]
    public void ZacetnoJabolko_NiVZacetnemObmocju5x5()
    {
        var definition = TestLevels.Definition();
        var layout = TestLevels.Layout(new Position(5, 5), new Position(4, 5), new Position(3, 5));
        var engine = new GameEngine(definition, layout, new SeededRandomSource(99));

        var snapshot = engine.Snapshot;
        Assert.NotNull(snapshot.Apple);
        var apple = snapshot.Apple!.Value;
        Assert.True(Math.Abs(apple.X - 5) > 2 || Math.Abs(apple.Y - 5) > 2);
        Assert.DoesNotContain(apple, snapshot.Snake);
    }
}
