using System.Collections.Immutable;
using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Mechanics;
using Kaca.Core.Random;

namespace Kaca.Tests;

public sealed class GuardsTests
{
    private static readonly GuardLoop LinearLoopA =
        new("A", [new(6, 5), new(7, 5), new(8, 5), new(9, 5), new(10, 5), new(11, 5), new(12, 5), new(13, 5), new(14, 5), new(15, 5)]);

    private static LevelDefinition GuardLevel(int width = 18, int height = 18, int speedHz = 11)
    {
        return TestLevels.Definition(
            number: 8,
            width: width,
            height: height,
            speedHz: speedHz,
            applesToWin: 14,
            edge: EdgeBehavior.Solid,
            mechanics: new MechanicSet(RockCount: 0, GuardLoopCount: 1));
    }

    [Fact]
    public void MilostInPariteta_Speed11()
    {
        Assert.False(Guards.ShouldMove(0, 11));
        Assert.False(Guards.ShouldMove(21, 11));
        Assert.False(Guards.ShouldMove(22, 11));
        Assert.True(Guards.ShouldMove(23, 11));
        Assert.False(Guards.ShouldMove(24, 11));
        Assert.True(Guards.ShouldMove(25, 11));
        Assert.True(Guards.ShouldMove(27, 11));
    }

    [Fact]
    public void Zanka_CiklicnoNaprej()
    {
        var cells = Enumerable.Range(0, 10).Select(i => new Position(i, 0)).ToImmutableArray();
        var loop = new GuardLoop("A", cells);

        var advanced = Guards.Advance(new GuardState(9, cells[9]), loop);
        Assert.Equal(0, advanced.Index);
        Assert.Equal(cells[0], advanced.Position);

        var next = Guards.Advance(new GuardState(0, cells[0]), loop);
        Assert.Equal(1, next.Index);
        Assert.Equal(cells[1], next.Position);
    }

    [Fact]
    public void CreateInitial_PostaviNaPrviClenZanke()
    {
        var layout = TestLevels.BuildLayout(guardLoops:
        [
            MazeTemplates.Level8GuardLoops[0],
            MazeTemplates.Level8GuardLoops[1],
        ]);

        var guards = Guards.CreateInitial(layout);

        Assert.Equal(2, guards.Count);
        Assert.Equal(new GuardState(0, MazeTemplates.Level8GuardLoops[0].Cells[0]), guards[0]);
        Assert.Equal(new GuardState(0, MazeTemplates.Level8GuardLoops[1].Cells[0]), guards[1]);
    }

    [Fact]
    public void Engine_MilostInPrviPremikPriStopnji8()
    {
        var definition = LevelCatalog.Get(8);
        var layout = LevelBuilder.Build(definition);
        var state = TestLevels.State(
            definition,
            layout,
            apple: new Position(16, 16),
            snake: [new Position(9, 9), new Position(8, 9), new Position(7, 9)],
            tick: 25);
        var engine = new GameEngine(definition, layout, new SeededRandomSource(definition.LayoutSeed));
        engine.Reset(state);

        var at26 = engine.Step(GameInput.None);
        Assert.Equal(26, at26.Snapshot.Tick);
        Assert.Equal(GamePhase.Playing, at26.Snapshot.Phase);
        Assert.Equal(new Position(10, 9), at26.Snapshot.Head);
        Assert.All(at26.Snapshot.Guards, g => Assert.Equal(0, g.Index));
        Assert.Equal(MazeTemplates.Level8LoopA[0], at26.Snapshot.Guards[0].Position);
        Assert.Equal(MazeTemplates.Level8LoopB[0], at26.Snapshot.Guards[1].Position);

        var at27 = engine.Step(GameInput.None);
        Assert.Equal(27, at27.Snapshot.Tick);
        Assert.Equal(GamePhase.Playing, at27.Snapshot.Phase);
        Assert.Equal(new Position(11, 9), at27.Snapshot.Head);
        Assert.All(at27.Snapshot.Guards, g => Assert.Equal(1, g.Index));
        Assert.Equal(MazeTemplates.Level8LoopA[1], at27.Snapshot.Guards[0].Position);
        Assert.Equal(MazeTemplates.Level8LoopB[1], at27.Snapshot.Guards[1].Position);

        var at28 = engine.Step(GameInput.TurnTo(Direction.Up));
        Assert.Equal(GamePhase.Playing, at28.Snapshot.Phase);
        Assert.All(at28.Snapshot.Guards, g => Assert.Equal(1, g.Index));

        var at29 = engine.Step(GameInput.TurnTo(Direction.Right));
        Assert.Equal(GamePhase.Playing, at29.Snapshot.Phase);
        Assert.All(at29.Snapshot.Guards, g => Assert.Equal(2, g.Index));
        Assert.Equal(MazeTemplates.Level8LoopA[2], at29.Snapshot.Guards[0].Position);
        Assert.Equal(MazeTemplates.Level8LoopB[2], at29.Snapshot.Guards[1].Position);
    }

    [Fact]
    public void Engine_GlavaSePremakneNaStrazarja_GuardCollision()
    {
        var definition = GuardLevel();
        var snake = new[] { new Position(5, 5), new Position(4, 5), new Position(3, 5) };
        var layout = TestLevels.BuildLayout(startSnake: snake, guardLoops: [LinearLoopA]);
        var state = TestLevels.State(definition, layout, apple: new Position(0, 17), snake: snake, tick: 21);
        var engine = new GameEngine(definition, layout, new SeededRandomSource(1));
        engine.Reset(state);

        var result = engine.Step(GameInput.None);

        Assert.Equal(22, result.Snapshot.Tick);
        Assert.Equal(GamePhase.GameOver, result.Snapshot.Phase);
        Assert.Equal(DeathCause.GuardCollision, result.Snapshot.DeathCause);
        Assert.Equal(new Position(6, 5), result.Snapshot.Head);
        Assert.Equal(new Position(6, 5), result.Snapshot.Guards[0].Position);
        var died = Assert.Single(result.Events.OfType<SnakeDied>());
        Assert.Equal(DeathCause.GuardCollision, died.Cause);
    }

    [Fact]
    public void Engine_StrazarStopiNaTelo_GuardCollision()
    {
        var definition = GuardLevel();
        var snake = new[] { new Position(5, 5), new Position(4, 5), new Position(3, 5) };
        var loop = new GuardLoop("A", [new Position(0, 0), new Position(5, 5), new Position(1, 0), new Position(2, 0), new Position(3, 0), new Position(4, 0), new Position(6, 0), new Position(7, 0), new Position(8, 0), new Position(9, 0)]);
        var layout = TestLevels.BuildLayout(startSnake: snake, guardLoops: [loop]);
        var state = TestLevels.State(definition, layout, apple: new Position(17, 17), snake: snake, tick: 21);
        var engine = new GameEngine(definition, layout, new SeededRandomSource(1));
        engine.Reset(state);

        var at22 = engine.Step(GameInput.None);
        Assert.Equal(GamePhase.Playing, at22.Snapshot.Phase);
        Assert.Equal(new Position(6, 5), at22.Snapshot.Head);
        Assert.Equal(new Position(0, 0), at22.Snapshot.Guards[0].Position);

        var at23 = engine.Step(GameInput.None);

        Assert.Equal(23, at23.Snapshot.Tick);
        Assert.Equal(GamePhase.GameOver, at23.Snapshot.Phase);
        Assert.Equal(DeathCause.GuardCollision, at23.Snapshot.DeathCause);
        Assert.Equal(new Position(7, 5), at23.Snapshot.Head);
        Assert.Equal(new Position(5, 5), at23.Snapshot.Guards[0].Position);
    }

    [Fact]
    public void Strazarja_SeNePremaknetaPoKoncuPoskusa()
    {
        var definition = GuardLevel();
        var snake = new[] { new Position(5, 5), new Position(4, 5), new Position(3, 5) };
        var layout = TestLevels.BuildLayout(startSnake: snake, guardLoops: [LinearLoopA]);
        var state = TestLevels.State(definition, layout, apple: new Position(0, 17), snake: snake, tick: 21);
        var engine = new GameEngine(definition, layout, new SeededRandomSource(1));
        engine.Reset(state);

        var dead = engine.Step(GameInput.None);
        Assert.Equal(GamePhase.GameOver, dead.Snapshot.Phase);

        var after = engine.Step(GameInput.None);
        Assert.Equal(22, after.Snapshot.Tick);
        Assert.Equal(dead.Snapshot.Guards.ToArray(), after.Snapshot.Guards.ToArray());
        Assert.Empty(after.Events);
    }

    [Fact]
    public void Strazarji_NikoliNisoKandidatZaJabolko()
    {
        var definition = LevelCatalog.Get(8);
        var layout = LevelBuilder.Build(definition);
        var loopCells = layout.GuardLoops
            .SelectMany(loop => loop.Cells)
            .ToHashSet();

        Assert.Equal(20, loopCells.Count);
        foreach (var cell in loopCells)
        {
            Assert.Contains(cell, layout.FoodBlocked);
        }

        for (var seed = 0; seed < 50; seed++)
        {
            var engine = new GameEngine(definition, layout, new SeededRandomSource(seed));
            Assert.NotNull(engine.Snapshot.Apple);
            Assert.DoesNotContain(engine.Snapshot.Apple!.Value, loopCells);
        }
    }
}
