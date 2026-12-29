using System.Collections.Immutable;
using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Mechanics;
using Kaca.Core.Random;

namespace Kaca.Tests;

public sealed class DragonAITests
{
    private static LevelDefinition DragonLevel(int width = 10, int height = 10, int speedHz = 12, int applesToWin = 16)
    {
        return TestLevels.Definition(
            number: 9,
            width: width,
            height: height,
            speedHz: speedHz,
            applesToWin: applesToWin,
            edge: EdgeBehavior.Solid,
            mechanics: new MechanicSet(RockCount: 0, Dragon: true));
    }

    private static LevelDefinition PlainLevel(int width = 10, int height = 10, int speedHz = 4)
    {
        return TestLevels.Definition(number: 1, width: width, height: height, speedHz: speedHz, edge: EdgeBehavior.Solid);
    }

    [Fact]
    public void MilostInPariteta_Speed12()
    {
        Assert.False(DragonAI.ShouldMove(11, 12));
        Assert.False(DragonAI.ShouldMove(12, 12));
        Assert.False(DragonAI.ShouldMove(13, 12));
        Assert.True(DragonAI.ShouldMove(14, 12));
        Assert.False(DragonAI.ShouldMove(15, 12));
        Assert.True(DragonAI.ShouldMove(16, 12));
        Assert.False(DragonAI.ShouldMove(17, 12));
        Assert.True(DragonAI.ShouldMove(18, 12));
    }

    [Fact]
    public void BFS_VrstniRedSosedov_GorDesnoDolLevo()
    {
        var definition = PlainLevel();
        var layout = TestLevels.BuildLayout();
        var dragon = new[] { new Position(1, 1), new Position(0, 1), new Position(0, 0), new Position(0, 2) };
        var player = new[] { new Position(9, 9) };

        // Več enako dolgih poti: desno je pred dol.
        Assert.Equal(Direction.Right, DragonAI.ChooseStep(definition, layout, dragon, player, new Position(3, 3)));

        // Dol je pred levo.
        Assert.Equal(Direction.Down, DragonAI.ChooseStep(definition, layout, dragon, player, new Position(0, 2)));

        // Gor je pred desno in levo.
        var dragon2 = new[] { new Position(2, 2), new Position(2, 3), new Position(2, 4), new Position(2, 5) };
        Assert.Equal(Direction.Up, DragonAI.ChooseStep(definition, layout, dragon2, player, new Position(2, 0)));

        // Edina najkrajša pot je levo.
        Assert.Equal(Direction.Left, DragonAI.ChooseStep(definition, layout, dragon2, player, new Position(0, 2)));
    }

    [Fact]
    public void BFS_SkalaPreusmeriPot()
    {
        var definition = PlainLevel();
        var dragon = new[] { new Position(1, 1), new Position(0, 1), new Position(0, 0), new Position(0, 2) };
        var player = new[] { new Position(9, 9) };

        // Brez skale bi šel desno; skala na (2,1) prisili prvi korak dol.
        var layout = TestLevels.BuildLayout(rocks: [new Position(2, 1)]);
        Assert.Equal(Direction.Down, DragonAI.ChooseStep(definition, layout, dragon, player, new Position(3, 3)));
    }

    [Fact]
    public void BFS_Ovire_VentPortalIgralcevaKaca()
    {
        var definition = PlainLevel();
        var dragon = new[] { new Position(2, 2), new Position(1, 2), new Position(1, 3), new Position(1, 4) };
        var player = new[] { new Position(9, 9) };
        var target = new Position(4, 2);
        Position[] blockingRocks = [new(2, 1), new(3, 1), new(4, 1)];

        var ventLayout = TestLevels.BuildLayout(rocks: blockingRocks, vents: [new Position(3, 2)]);
        Assert.Equal(Direction.Down, DragonAI.ChooseStep(definition, ventLayout, dragon, player, target));

        var portalLayout = TestLevels.BuildLayout(rocks: blockingRocks, portals: [new PortalPair('A', new Position(3, 2), new Position(8, 8))]);
        Assert.Equal(Direction.Down, DragonAI.ChooseStep(definition, portalLayout, dragon, player, target));

        var playerLayout = TestLevels.BuildLayout(rocks: blockingRocks);
        var playerOnPath = new[] { new Position(3, 2), new Position(9, 9), new Position(9, 8) };
        Assert.Equal(Direction.Down, DragonAI.ChooseStep(definition, playerLayout, dragon, playerOnPath, target));

        var rockLayout = TestLevels.BuildLayout(rocks: [.. blockingRocks, new Position(3, 2)]);
        Assert.Equal(Direction.Down, DragonAI.ChooseStep(definition, rockLayout, dragon, player, target));
    }

    [Fact]
    public void BFS_LastnoTeloJeOvira_RazenRaca()
    {
        var definition = PlainLevel();
        var layout = TestLevels.BuildLayout();
        var player = new[] { new Position(9, 9) };

        // Lastno telo blokira neposredno pot levo; pot okoli po vrhu se začne z gor.
        var dragon = new[] { new Position(2, 2), new Position(1, 2), new Position(1, 3), new Position(1, 4) };
        Assert.Equal(Direction.Up, DragonAI.ChooseStep(definition, layout, dragon, player, new Position(0, 2)));

        // Rep, ki se umika, je dovoljen cilj: glava gre desno na polje repa.
        var dragonTail = new[] { new Position(2, 2), new Position(2, 1), new Position(3, 1), new Position(3, 2) };
        Assert.Equal(Direction.Right, DragonAI.ChooseStep(definition, layout, dragonTail, player, new Position(3, 2)));
    }

    [Fact]
    public void BFS_BrezPoti_VrneNull()
    {
        var definition = PlainLevel();
        var layout = TestLevels.BuildLayout(rocks: [new Position(1, 0), new Position(0, 1)]);
        var dragon = new[] { new Position(5, 5), new Position(5, 6), new Position(5, 7), new Position(5, 8) };
        var player = new[] { new Position(9, 9) };

        Assert.Null(DragonAI.ChooseStep(definition, layout, dragon, player, new Position(0, 0)));
        Assert.Null(DragonAI.ChooseStep(definition, layout, dragon, player, null));
    }

    [Fact]
    public void Napredovanje_OhraniDolzino4()
    {
        var segments = new[] { new Position(16, 18), new Position(17, 18), new Position(18, 18), new Position(19, 18) }.ToImmutableArray();

        var moved = DragonAI.Advance(segments, Direction.Left);

        Assert.Equal(
            new[] { new Position(15, 18), new Position(16, 18), new Position(17, 18), new Position(18, 18) },
            moved.ToArray());
    }

    [Fact]
    public void Trki_PomozneMetode()
    {
        var dragon = new[] { new Position(1, 1), new Position(2, 2) };

        Assert.True(DragonAI.TouchesSnake(dragon, [new Position(5, 5), new Position(2, 2)]));
        Assert.False(DragonAI.TouchesSnake(dragon, [new Position(5, 5), new Position(3, 3)]));
        Assert.True(DragonAI.HeadTouchesDragon(dragon, new Position(2, 2)));
        Assert.False(DragonAI.HeadTouchesDragon(dragon, new Position(3, 3)));
    }

    [Fact]
    public void Engine_MilostInPrviPremikPriStopnji9()
    {
        var definition = LevelCatalog.Get(9);
        var layout = LevelBuilder.Build(definition);
        var dragonStart = layout.DragonStart;
        var appleBefore = new Position(15, 18);
        var state = TestLevels.State(
            definition,
            layout,
            apple: appleBefore,
            snake: [new Position(10, 10), new Position(9, 10), new Position(8, 10)],
            tick: 11);
        var engine = new GameEngine(definition, layout, new SeededRandomSource(1));
        engine.Reset(state);

        var at12 = engine.Step(GameInput.None);
        Assert.Equal(12, at12.Snapshot.Tick);
        Assert.Equal(dragonStart.ToArray(), at12.Snapshot.Dragon.Segments.ToArray());
        Assert.Equal(Direction.Left, at12.Snapshot.Dragon.Direction);

        var at13 = engine.Step(GameInput.None);
        Assert.Equal(13, at13.Snapshot.Tick);
        Assert.Equal(dragonStart.ToArray(), at13.Snapshot.Dragon.Segments.ToArray());

        var at14 = engine.Step(GameInput.None);
        Assert.Equal(14, at14.Snapshot.Tick);
        Assert.Equal(
            new[] { new Position(15, 18), new Position(16, 18), new Position(17, 18), new Position(18, 18) },
            at14.Snapshot.Dragon.Segments.ToArray());
        Assert.Equal(Direction.Left, at14.Snapshot.Dragon.Direction);
        Assert.Equal(4, at14.Snapshot.Dragon.Length);
        Assert.Contains(at14.Events, e => e is DragonStoleApple);
        Assert.Contains(at14.Events, e => e is FoodSpawned);
        Assert.Equal(0, at14.Snapshot.ApplesEaten);
        Assert.Equal(0, at14.Snapshot.Score);
        Assert.NotNull(at14.Snapshot.Apple);
        Assert.NotEqual(appleBefore, at14.Snapshot.Apple);

        var at15 = engine.Step(GameInput.None);
        Assert.Equal(15, at15.Snapshot.Tick);
        Assert.Equal(at14.Snapshot.Dragon.Segments.ToArray(), at15.Snapshot.Dragon.Segments.ToArray());
        Assert.Equal(GamePhase.Playing, at15.Snapshot.Phase);
    }

    [Fact]
    public void Engine_GlavaNaZmaja_DragonCollision()
    {
        var definition = PlainLevel();
        var dragonStart = new[] { new Position(6, 5), new Position(7, 5), new Position(8, 5), new Position(9, 5) };
        var snake = new[] { new Position(5, 5), new Position(4, 5), new Position(3, 5) };
        var layout = TestLevels.BuildLayout(startSnake: snake, dragonStart: dragonStart);
        var state = TestLevels.State(definition, layout, apple: new Position(1, 1), snake: snake);
        var engine = new GameEngine(definition, layout, new SeededRandomSource(1));
        engine.Reset(state);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.GameOver, result.Snapshot.Phase);
        Assert.Equal(DeathCause.DragonCollision, result.Snapshot.DeathCause);
        Assert.Equal(new Position(6, 5), result.Snapshot.Head);
        Assert.Equal(dragonStart, result.Snapshot.Dragon.Segments.ToArray());
        var died = Assert.Single(result.Events.OfType<SnakeDied>());
        Assert.Equal(DeathCause.DragonCollision, died.Cause);
    }

    [Fact]
    public void Engine_BrezPoti_ZmajMiruje()
    {
        var definition = PlainLevel(speedHz: 4);
        var dragonStart = new[] { new Position(5, 5), new Position(5, 6), new Position(5, 7), new Position(5, 8) };
        var snake = new[] { new Position(8, 8), new Position(7, 8), new Position(6, 8) };
        var layout = TestLevels.BuildLayout(
            startSnake: snake,
            rocks: [new Position(1, 0), new Position(0, 1)],
            dragonStart: dragonStart);
        var state = TestLevels.State(definition, layout, apple: new Position(0, 0), snake: snake, tick: 5);
        var engine = new GameEngine(definition, layout, new SeededRandomSource(1));
        engine.Reset(state);

        var result = engine.Step(GameInput.None);

        Assert.Equal(6, result.Snapshot.Tick);
        Assert.Equal(GamePhase.Playing, result.Snapshot.Phase);
        Assert.Equal(dragonStart, result.Snapshot.Dragon.Segments.ToArray());
        Assert.Equal(Direction.Left, result.Snapshot.Dragon.Direction);
        Assert.Equal(new Position(9, 8), result.Snapshot.Head);
    }

    [Fact]
    public void ZacetniSegmentiZmaja_SoRezerviraniInLocijiviPoOdklepu()
    {
        var definition = LevelCatalog.Get(9);
        var layout = LevelBuilder.Build(definition);
        var portalCells = layout.Portals.SelectMany(p => new[] { p.A, p.B }).ToHashSet();

        Assert.Equal(4, layout.DragonStart.Length);
        Assert.Equal(
            new[] { new Position(16, 18), new Position(17, 18), new Position(18, 18), new Position(19, 18) },
            layout.DragonStart.ToArray());
        foreach (var segment in layout.DragonStart)
        {
            Assert.DoesNotContain(segment, layout.Rocks);
            Assert.DoesNotContain(segment, portalCells);
            Assert.DoesNotContain(segment, layout.Vents);
            Assert.DoesNotContain(segment, layout.FoodBlocked);
        }

        for (var seed = 0; seed < 30; seed++)
        {
            var engine = new GameEngine(definition, layout, new SeededRandomSource(seed));
            var apple = engine.Snapshot.Apple;
            Assert.NotNull(apple);
            Assert.DoesNotContain(apple!.Value, engine.Snapshot.Dragon.Segments);
            Assert.DoesNotContain(apple.Value, layout.Rocks);
            Assert.DoesNotContain(apple.Value, portalCells);
            Assert.DoesNotContain(apple.Value, layout.Vents);
            Assert.DoesNotContain(apple.Value, engine.Snapshot.Snake);
        }
    }
}
