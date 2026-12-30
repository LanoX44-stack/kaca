using System.Collections.Immutable;
using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Random;

namespace Kaca.Tests;

public sealed class LevelCatalogTests
{
    [Fact]
    public void Katalog_UstrezaNormativniTabeli()
    {
        (int Number, string Id, string Name, int W, int H, int Speed, int Apples, EdgeBehavior Edge, int Rocks, int Portals, bool Fog, int IceBlocks, int Vents, int Guards, bool Dragon)[] expected =
        [
            (1, "level-1", "Mladi travnik", 10, 10, 6, 6, EdgeBehavior.Wrap, 0, 0, false, 0, 0, 0, false),
            (2, "level-2", "Sadovnjak", 12, 12, 7, 8, EdgeBehavior.Wrap, 8, 0, false, 0, 0, 0, false),
            (3, "level-3", "Kameniti most", 14, 14, 8, 10, EdgeBehavior.Solid, 12, 0, false, 0, 0, 0, false),
            (4, "level-4", "Vrtinci", 14, 14, 9, 11, EdgeBehavior.Solid, 10, 2, false, 0, 0, 0, false),
            (5, "level-5", "Nočni gozd", 16, 16, 10, 12, EdgeBehavior.Solid, 14, 0, true, 0, 0, 0, false),
            (6, "level-6", "Ledena trdnjava", 16, 16, 11, 14, EdgeBehavior.Solid, 14, 0, false, 5, 0, 0, false),
            (7, "level-7", "Ognjeni rudnik", 18, 18, 12, 15, EdgeBehavior.Solid, 16, 0, false, 0, 3, 0, false),
            (8, "level-8", "Kraljevi labirint", 18, 18, 13, 16, EdgeBehavior.Solid, 24, 0, false, 0, 0, 2, false),
            (9, "level-9", "Zmajev prestol", 20, 20, 14, 21, EdgeBehavior.Solid, 24, 2, false, 0, 3, 0, true),
        ];

        Assert.Equal(9, LevelCatalog.All.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            var e = expected[i];
            var level = LevelCatalog.All[i];
            Assert.Equal(e.Number, level.Number);
            Assert.Equal(e.Id, level.Id);
            Assert.Equal(e.Name, level.Name);
            Assert.Equal(e.W, level.Width);
            Assert.Equal(e.H, level.Height);
            Assert.Equal(e.Speed, level.SpeedHz);
            Assert.Equal(e.Apples, level.ApplesToWin);
            Assert.Equal(e.Edge, level.Edge);
            Assert.Equal(e.Rocks, level.Mechanics.RockCount);
            Assert.Equal(e.Portals, level.Mechanics.PortalPairs);
            Assert.Equal(e.Fog, level.Mechanics.Fog);
            Assert.Equal(e.IceBlocks, level.Mechanics.IceBlockCount);
            Assert.Equal(e.Vents, level.Mechanics.FireVentCount);
            Assert.Equal(e.Guards, level.Mechanics.GuardLoopCount);
            Assert.Equal(e.Dragon, level.Mechanics.Dragon);
            Assert.Equal(1000 + e.Number, level.LayoutSeed);
            Assert.Equal(e.Id, LevelCatalog.Get(e.Number).Id);
        }

        Assert.Equal(113, LevelCatalog.All.Sum(l => l.ApplesToWin));
        Assert.Equal(9, LevelCatalog.All.Select(l => l.Id).Distinct().Count());
        Assert.Throws<ArgumentOutOfRangeException>(() => LevelCatalog.Get(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => LevelCatalog.Get(10));
    }

    [Fact]
    public void VsakaStopnja_SeZgradiInPrestaneValidator()
    {
        foreach (var definition in LevelCatalog.All)
        {
            var layout = LevelBuilder.Build(definition);
            var validation = LevelValidator.Validate(definition, layout);

            Assert.True(validation.IsSuccess, $"{definition.Id}: {validation.Error?.Code} {validation.Error?.Message}");
            Assert.Equal(3, layout.StartSnake.Length);
            var head = new Position(definition.Width / 2, definition.Height / 2);
            Assert.Equal(head, layout.StartSnake[0]);
            Assert.Equal(head.Translate(Direction.Left), layout.StartSnake[1]);
            Assert.Equal(head.Translate(Direction.Left).Translate(Direction.Left), layout.StartSnake[2]);
        }
    }

    [Fact]
    public void VsakaStopnja_ImaNatankoPredpisaneMehanike()
    {
        foreach (var definition in LevelCatalog.All)
        {
            var layout = LevelBuilder.Build(definition);
            Assert.Equal(definition.Mechanics.RockCount, layout.Rocks.Count);
            Assert.Equal(definition.Mechanics.PortalPairs, layout.Portals.Length);
            Assert.Equal(definition.Mechanics.IceTileCount, layout.IceTiles.Count);
            Assert.Equal(definition.Mechanics.FireVentCount, layout.Vents.Count);
            Assert.Equal(definition.Mechanics.GuardLoopCount, layout.GuardLoops.Length);
            Assert.Equal(definition.Mechanics.Dragon ? 4 : 0, layout.DragonStart.Length);

            foreach (var rock in layout.Rocks)
            {
                Assert.False(LevelBuilder.IsInStartRegion(rock, definition));
            }

            foreach (var portal in layout.Portals)
            {
                Assert.False(LevelBuilder.IsInStartRegion(portal.A, definition));
                Assert.False(LevelBuilder.IsInStartRegion(portal.B, definition));
                Assert.DoesNotContain(portal.A, layout.Rocks);
                Assert.DoesNotContain(portal.B, layout.Rocks);
            }
        }
    }

    [Fact]
    public void Stopnja6_ImaPetBlokov2x2()
    {
        var definition = LevelCatalog.Get(6);
        var layout = LevelBuilder.Build(definition);
        var remaining = new HashSet<Position>(layout.IceTiles);
        var blocks = 0;

        while (remaining.Count > 0)
        {
            var start = remaining.MinBy(p => p.Y * 100 + p.X);
            var cells = new HashSet<Position> { start };
            var queue = new Queue<Position>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var neighbor in current.Neighbors())
                {
                    if (remaining.Contains(neighbor) && cells.Add(neighbor))
                    {
                        queue.Enqueue(neighbor);
                    }
                }
            }

            Assert.Equal(4, cells.Count);
            var minX = cells.Min(p => p.X);
            var maxX = cells.Max(p => p.X);
            var minY = cells.Min(p => p.Y);
            var maxY = cells.Max(p => p.Y);
            Assert.Equal(1, maxX - minX);
            Assert.Equal(1, maxY - minY);
            foreach (var cell in cells)
            {
                remaining.Remove(cell);
            }

            blocks++;
        }

        Assert.Equal(5, blocks);
    }

    [Fact]
    public void Stopnja8_UporabljaFiksniLabirint()
    {
        var definition = LevelCatalog.Get(8);
        var layout = LevelBuilder.Build(definition);

        Assert.Equal(18, MazeTemplates.Level8.Length);
        Assert.All(MazeTemplates.Level8, row => Assert.Equal(18, row.Length));
        Assert.Equal(24, layout.Rocks.Count);
        Assert.Equal(24, layout.Rocks.Count(p => MazeTemplates.Level8[p.Y][p.X] == '#'));
        Assert.Equal(2, layout.GuardLoops.Length);
        Assert.Equal(10, layout.GuardLoops[0].Cells.Length);
        Assert.Equal(10, layout.GuardLoops[1].Cells.Length);
        Assert.Equal(new Position(9, 9), layout.StartSnake[0]);
        Assert.Equal(new Position(8, 9), layout.StartSnake[1]);
        Assert.Equal(new Position(7, 9), layout.StartSnake[2]);

        foreach (var loop in layout.GuardLoops)
        {
            Assert.All(loop.Cells, cell => Assert.Equal('.', MazeTemplates.Level8[cell.Y][cell.X]));
        }

        var free = 18 * 18 - layout.Rocks.Count;
        Assert.Equal(300, free);
        Assert.True(LevelValidator.Validate(definition, layout).IsSuccess);
    }

    [Fact]
    public void Gradnja_JeDeterministicna()
    {
        foreach (var definition in LevelCatalog.All)
        {
            var first = LevelBuilder.Build(definition);
            var second = LevelBuilder.Build(definition);
            var explicitSeed = LevelBuilder.Build(definition, new SeededRandomSource(definition.LayoutSeed));

            Assert.Equal(first, second);
            Assert.Equal(first, explicitSeed);
        }

        var changed = LevelBuilder.Build(LevelCatalog.Get(2), new SeededRandomSource(555));
        var original = LevelBuilder.Build(LevelCatalog.Get(2));
        Assert.NotEqual(original, changed);
        Assert.True(LevelValidator.Validate(LevelCatalog.Get(2), changed).IsSuccess);
    }

    [Fact]
    public void Stopnja9_ImaPravilneZacetneSegmenteZmaja()
    {
        var definition = LevelCatalog.Get(9);
        var layout = LevelBuilder.Build(definition);

        Assert.Equal(
            new[]
            {
                new Position(16, 18),
                new Position(17, 18),
                new Position(18, 18),
                new Position(19, 18),
            },
            layout.DragonStart.ToArray());
    }

    [Fact]
    public void FoodBlocked_NeVsebujeLedInNeDovoliJabolkaNaSkalah()
    {
        var level6 = LevelCatalog.Get(6);
        var layout6 = LevelBuilder.Build(level6);
        Assert.All(layout6.IceTiles, ice => Assert.DoesNotContain(ice, layout6.FoodBlocked));

        var level2 = LevelCatalog.Get(2);
        var layout2 = LevelBuilder.Build(level2);
        Assert.All(layout2.Rocks, rock => Assert.Contains(rock, layout2.FoodBlocked));
    }
}
