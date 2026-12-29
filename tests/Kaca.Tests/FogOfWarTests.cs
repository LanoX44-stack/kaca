using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Mechanics;
using Kaca.Core.Random;

namespace Kaca.Tests;

public sealed class FogOfWarTests
{
    [Fact]
    public void Fog_Radij_4JeLit_5NiLit()
    {
        var head = new Position(8, 8);

        Assert.Equal(CellVisibility.Lit, FogOfWar.Classify(new Position(8, 4), head, new HashSet<Position>(), fogEnabled: true));
        Assert.Equal(CellVisibility.Lit, FogOfWar.Classify(new Position(12, 8), head, new HashSet<Position>(), fogEnabled: true));
        Assert.Equal(CellVisibility.Lit, FogOfWar.Classify(new Position(10, 10), head, new HashSet<Position>(), fogEnabled: true));
        Assert.Equal(CellVisibility.Hidden, FogOfWar.Classify(new Position(8, 3), head, new HashSet<Position>(), fogEnabled: true));
        Assert.Equal(CellVisibility.Hidden, FogOfWar.Classify(new Position(13, 8), head, new HashSet<Position>(), fogEnabled: true));
        Assert.Equal(CellVisibility.Hidden, FogOfWar.Classify(new Position(11, 10), head, new HashSet<Position>(), fogEnabled: true));
        Assert.True(FogOfWar.IsWithinVision(new Position(12, 8), head));
        Assert.False(FogOfWar.IsWithinVision(new Position(13, 8), head));
    }

    [Fact]
    public void Fog_BrezMegle_JeVseLit()
    {
        var head = new Position(0, 0);
        Assert.Equal(CellVisibility.Lit, FogOfWar.Classify(new Position(15, 15), head, new HashSet<Position>(), fogEnabled: false));
    }

    [Fact]
    public void Fog_Spomin_NaSkalo_JeRemembered()
    {
        var fog = new FogOfWar();
        var rock = new Position(12, 8);
        var layout = TestLevels.BuildLayout(rocks: [rock, new Position(15, 15)]);

        fog.Update(new Position(8, 8), layout);

        Assert.Contains(rock, fog.SeenStatic);
        Assert.DoesNotContain(new Position(15, 15), fog.SeenStatic);

        var farHead = new Position(1, 1);
        Assert.Equal(CellVisibility.Remembered, fog.Classify(rock, farHead, fogEnabled: true));
        Assert.Equal(CellVisibility.Hidden, fog.Classify(new Position(15, 15), farHead, fogEnabled: true));
    }

    [Fact]
    public void Fog_DinamicnaVsebina_JeHidden_DoklerNiBlizu()
    {
        var fog = new FogOfWar();
        var head = new Position(8, 8);
        var apple = new Position(8, 3);
        var snakeSegment = new Position(13, 8);

        Assert.Equal(CellVisibility.Hidden, fog.Classify(apple, head, fogEnabled: true));
        Assert.Equal(CellVisibility.Hidden, fog.Classify(snakeSegment, head, fogEnabled: true));

        Assert.Equal(CellVisibility.Lit, fog.Classify(apple, new Position(8, 5), fogEnabled: true));
        Assert.Equal(CellVisibility.Lit, fog.Classify(snakeSegment, new Position(9, 8), fogEnabled: true));
    }

    [Fact]
    public void Fog_Engine_BeležiVidenoStatičnoTerro()
    {
        var definition = LevelCatalog.Get(5);
        var layout = LevelBuilder.Build(definition);
        var head = new Position(definition.Width / 2, definition.Height / 2);
        var engine = new GameEngine(definition, layout, new SeededRandomSource(definition.LayoutSeed));

        var expectedInitially = layout.Rocks.Where(r => r.ManhattanDistance(head) <= FogOfWar.VisionRadius).ToHashSet();
        Assert.True(expectedInitially.SetEquals(engine.Snapshot.SeenStatic));

        var result = engine.Step(GameInput.None);
        var newHead = result.Snapshot.Head;
        var expectedAfter = layout.Rocks.Where(r => r.ManhattanDistance(head) <= FogOfWar.VisionRadius || r.ManhattanDistance(newHead) <= FogOfWar.VisionRadius).ToHashSet();
        Assert.True(expectedAfter.SetEquals(result.Snapshot.SeenStatic));
    }

    [Fact]
    public void Fog_NeSpremeniPotekaIgre()
    {
        var fogDefinition = LevelCatalog.Get(5);
        var clearDefinition = fogDefinition with { Mechanics = fogDefinition.Mechanics with { Fog = false } };
        var layout = LevelBuilder.Build(fogDefinition);

        var fogEngine = new GameEngine(fogDefinition, layout, new SeededRandomSource(4242));
        var clearEngine = new GameEngine(clearDefinition, layout, new SeededRandomSource(4242));

        var inputs = new[]
        {
            GameInput.TurnTo(Direction.Down), GameInput.None, GameInput.None, GameInput.TurnTo(Direction.Right),
            GameInput.None, GameInput.TurnTo(Direction.Up), GameInput.None, GameInput.TurnTo(Direction.Right),
            GameInput.None, GameInput.None, GameInput.TurnTo(Direction.Down), GameInput.None,
            GameInput.TurnTo(Direction.Left), GameInput.None, GameInput.None, GameInput.TurnTo(Direction.Up),
        };

        for (var i = 0; i < inputs.Length; i++)
        {
            var fogStep = fogEngine.Step(inputs[i]);
            var clearStep = clearEngine.Step(inputs[i]);

            Assert.Equal(fogStep.Snapshot.Tick, clearStep.Snapshot.Tick);
            Assert.Equal(fogStep.Snapshot.Phase, clearStep.Snapshot.Phase);
            Assert.Equal(fogStep.Snapshot.Snake.ToArray(), clearStep.Snapshot.Snake.ToArray());
            Assert.Equal(fogStep.Snapshot.Apple, clearStep.Snapshot.Apple);
            Assert.Equal(fogStep.Snapshot.ApplesEaten, clearStep.Snapshot.ApplesEaten);
            Assert.Equal(fogStep.Snapshot.Score, clearStep.Snapshot.Score);
            Assert.Equal(fogStep.Snapshot.Guards.ToArray(), clearStep.Snapshot.Guards.ToArray());
            Assert.Equal(fogStep.Snapshot.Dragon, clearStep.Snapshot.Dragon);
            Assert.Equal(fogStep.Snapshot.DeathCause, clearStep.Snapshot.DeathCause);
            Assert.Equal(fogStep.Events.ToArray(), clearStep.Events.ToArray());
        }

        // Korekcija: Definition se med definicijama razlikuje, zato primerjamo le igralne dele.
        Assert.True(fogDefinition.Mechanics.Fog);
        Assert.False(clearDefinition.Mechanics.Fog);
    }

    [Fact]
    public void Fog_5x5ZacetnoObmocje_PrvoJabolkoZunajObmocja()
    {
        var fogDefinition = LevelCatalog.Get(5);
        var clearDefinition = fogDefinition with { Mechanics = fogDefinition.Mechanics with { Fog = false } };
        var layout = LevelBuilder.Build(fogDefinition);

        var fogEngine = new GameEngine(fogDefinition, layout, new SeededRandomSource(77));
        var clearEngine = new GameEngine(clearDefinition, layout, new SeededRandomSource(77));

        Assert.Equal(clearEngine.Snapshot.Apple, fogEngine.Snapshot.Apple);
        Assert.NotNull(fogEngine.Snapshot.Apple);
        Assert.False(LevelBuilder.IsInStartRegion(fogEngine.Snapshot.Apple!.Value, fogDefinition));
    }
}
