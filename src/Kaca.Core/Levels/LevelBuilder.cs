using System.Collections.Immutable;
using Kaca.Core.Game;
using Kaca.Core.Random;

namespace Kaca.Core.Levels;

/// <summary>Deterministični graditelj postavitve stopnje iz njene definicije.</summary>
public static class LevelBuilder
{
    public const int StartAreaRadius = 2;

    public static LevelLayout Build(LevelDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return Build(definition, new SeededRandomSource(definition.LayoutSeed));
    }

    public static LevelLayout Build(LevelDefinition definition, IRandomSource random)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(random);

        if (definition.Number == 8)
        {
            return BuildLevel8(definition);
        }

        var startSnake = CreateStartSnake(definition);
        var startRegion = StartRegion(definition);
        var occupied = new HashSet<Position>(startRegion);
        foreach (var segment in startSnake)
        {
            occupied.Add(segment);
        }

        var portals = ImmutableArray.CreateBuilder<PortalPair>();
        var portalCells = new HashSet<Position>();
        var ventCells = new HashSet<Position>();
        var iceTiles = new HashSet<Position>();
        var rocks = new HashSet<Position>();
        var dragonStart = ImmutableArray<Position>.Empty;

        // 1. Portali (stopnji 4 in 9).
        if (definition.Mechanics.PortalPairs > 0)
        {
            foreach (var pair in PortalPairsFor(definition, occupied))
            {
                portals.Add(pair);
                portalCells.Add(pair.A);
                portalCells.Add(pair.B);
                occupied.Add(pair.A);
                occupied.Add(pair.B);
            }
        }

        // 2. Ognjene odprtine (stopnji 7 in 9).
        if (definition.Mechanics.FireVentCount > 0)
        {
            foreach (var vent in VentCellsFor(definition, occupied))
            {
                ventCells.Add(vent);
                occupied.Add(vent);
            }
        }

        // 3. Zmaj (stopnja 9).
        if (definition.Mechanics.Dragon)
        {
            dragonStart = DragonStartFor(definition);
            foreach (var segment in dragonStart)
            {
                occupied.Add(segment);
            }
        }

        // 4. Ledeni bloki 2 x 2 (stopnja 6).
        for (var block = 0; block < definition.Mechanics.IceBlockCount; block++)
        {
            var candidates = FindIceBlockCandidates(definition, occupied, startRegion);
            if (candidates.Count == 0)
            {
                break;
            }

            var chosen = candidates[random.NextInt(0, candidates.Count)];
            foreach (var cell in BlockCells(chosen))
            {
                iceTiles.Add(cell);
                occupied.Add(cell);
            }
        }

        // 5. Skale po parih, zrcaljene čez sredino mreže.
        PlaceRocks(definition, random, occupied, rocks, startRegion);

        var foodBlocked = ImmutableHashSet.CreateBuilder<Position>();
        foreach (var rock in rocks)
        {
            foodBlocked.Add(rock);
        }

        foreach (var portal in portalCells)
        {
            foodBlocked.Add(portal);
        }

        foreach (var vent in ventCells)
        {
            foodBlocked.Add(vent);
        }

        foreach (var segment in startSnake)
        {
            foodBlocked.Add(segment);
        }

        return new LevelLayout
        {
            Rocks = rocks.ToImmutableHashSet(),
            Portals = portals.ToImmutable(),
            IceTiles = iceTiles.ToImmutableHashSet(),
            Vents = ventCells.ToImmutableHashSet(),
            DragonStart = dragonStart,
            FoodBlocked = foodBlocked.ToImmutable(),
            StartSnake = startSnake,
        };
    }

    public static ImmutableArray<Position> CreateStartSnake(LevelDefinition definition)
    {
        var head = new Position(definition.Width / 2, definition.Height / 2);
        var body = head.Translate(Direction.Left);
        var tail = body.Translate(Direction.Left);
        return [head, body, tail];
    }

    public static ImmutableHashSet<Position> StartRegion(LevelDefinition definition)
    {
        var head = new Position(definition.Width / 2, definition.Height / 2);
        var builder = ImmutableHashSet.CreateBuilder<Position>();
        for (var dy = -StartAreaRadius; dy <= StartAreaRadius; dy++)
        {
            for (var dx = -StartAreaRadius; dx <= StartAreaRadius; dx++)
            {
                var position = new Position(head.X + dx, head.Y + dy);
                if (position.IsWithin(definition.Width, definition.Height))
                {
                    builder.Add(position);
                }
            }
        }

        return builder.ToImmutable();
    }

    public static bool IsInStartRegion(Position position, LevelDefinition definition)
    {
        var head = new Position(definition.Width / 2, definition.Height / 2);
        return Math.Abs(position.X - head.X) <= StartAreaRadius
            && Math.Abs(position.Y - head.Y) <= StartAreaRadius;
    }

    private static LevelLayout BuildLevel8(LevelDefinition definition)
    {
        var rocks = MazeTemplates.Level8Rocks();
        var startSnake = CreateStartSnake(definition);
        var guardLoops = MazeTemplates.Level8GuardLoops;

        var foodBlocked = ImmutableHashSet.CreateBuilder<Position>();
        foreach (var rock in rocks)
        {
            foodBlocked.Add(rock);
        }

        foreach (var loop in guardLoops)
        {
            foreach (var cell in loop.Cells)
            {
                foodBlocked.Add(cell);
            }
        }

        foreach (var segment in startSnake)
        {
            foodBlocked.Add(segment);
        }

        return new LevelLayout
        {
            Rocks = rocks,
            StartSnake = startSnake,
            GuardLoops = guardLoops,
            FoodBlocked = foodBlocked.ToImmutable(),
        };
    }

    private static IEnumerable<PortalPair> PortalPairsFor(LevelDefinition definition, HashSet<Position> occupied)
    {
        if (definition.Number == 4)
        {
            yield return new PortalPair('A', new Position(1, 1), new Position(12, 1));
            yield return new PortalPair('B', new Position(1, 12), new Position(12, 12));
            yield break;
        }

        if (definition.Number == 9)
        {
            yield return new PortalPair('A', new Position(1, 1), new Position(18, 1));
            yield return new PortalPair('B', new Position(1, 18), new Position(18, 8));
            yield break;
        }

        var count = definition.Mechanics.PortalPairs;
        var labels = "ABCDEFGH";
        var used = new HashSet<Position>(occupied);
        for (var i = 0; i < count; i++)
        {
            var endpoints = new List<Position>(2);
            for (var y = 0; y < definition.Height && endpoints.Count < 2; y++)
            {
                for (var x = 0; x < definition.Width && endpoints.Count < 2; x++)
                {
                    var candidate = new Position(x, y);
                    if (!used.Contains(candidate) && !IsInStartRegion(candidate, definition))
                    {
                        endpoints.Add(candidate);
                        used.Add(candidate);
                    }
                }
            }

            if (endpoints.Count == 2)
            {
                yield return new PortalPair(labels[i % labels.Length], endpoints[0], endpoints[1]);
            }
        }
    }

    private static IEnumerable<Position> VentCellsFor(LevelDefinition definition, HashSet<Position> occupied)
    {
        var desired = definition.Mechanics.FireVentCount;
        var candidates = new List<Position>();
        if (definition.Number is 7 or 9)
        {
            candidates.Add(new Position(4, 4));
            candidates.Add(new Position(definition.Width - 5, 4));
            candidates.Add(new Position(4, definition.Height - 5));
        }
        else
        {
            for (var y = 0; y < definition.Height; y++)
            {
                for (var x = 0; x < definition.Width; x++)
                {
                    candidates.Add(new Position(x, y));
                }
            }
        }

        var yielded = 0;
        foreach (var candidate in candidates)
        {
            if (yielded >= desired)
            {
                yield break;
            }

            if (occupied.Contains(candidate) || IsInStartRegion(candidate, definition))
            {
                continue;
            }

            yielded++;
            yield return candidate;
        }
    }

    private static ImmutableArray<Position> DragonStartFor(LevelDefinition definition)
    {
        var y = definition.Height - 2;
        return
        [
            new Position(definition.Width - 4, y),
            new Position(definition.Width - 3, y),
            new Position(definition.Width - 2, y),
            new Position(definition.Width - 1, y),
        ];
    }

    private static List<Position> FindIceBlockCandidates(
        LevelDefinition definition,
        HashSet<Position> occupied,
        ImmutableHashSet<Position> startRegion)
    {
        var candidates = new List<Position>();
        for (var y = 0; y < definition.Height - 1; y++)
        {
            for (var x = 0; x < definition.Width - 1; x++)
            {
                var topLeft = new Position(x, y);
                var fits = true;
                foreach (var cell in BlockCells(topLeft))
                {
                    if (!cell.IsWithin(definition.Width, definition.Height)
                        || occupied.Contains(cell)
                        || startRegion.Contains(cell))
                    {
                        fits = false;
                        break;
                    }
                }

                if (fits)
                {
                    candidates.Add(topLeft);
                }
            }
        }

        return candidates;
    }

    private static IEnumerable<Position> BlockCells(Position topLeft)
    {
        yield return topLeft;
        yield return new Position(topLeft.X + 1, topLeft.Y);
        yield return new Position(topLeft.X, topLeft.Y + 1);
        yield return new Position(topLeft.X + 1, topLeft.Y + 1);
    }

    private static void PlaceRocks(
        LevelDefinition definition,
        IRandomSource random,
        HashSet<Position> occupied,
        HashSet<Position> rocks,
        ImmutableHashSet<Position> startRegion)
    {
        var target = definition.Mechanics.RockCount;
        var attempts = 0;
        while (rocks.Count < target && attempts++ < 20000)
        {
            var first = new Position(random.NextInt(0, definition.Width), random.NextInt(0, definition.Height));
            var second = new Position(definition.Width - 1 - first.X, definition.Height - 1 - first.Y);
            if (first == second)
            {
                continue;
            }

            if (occupied.Contains(first) || occupied.Contains(second)
                || startRegion.Contains(first) || startRegion.Contains(second)
                || rocks.Contains(first) || rocks.Contains(second))
            {
                continue;
            }

            rocks.Add(first);
            rocks.Add(second);
            occupied.Add(first);
            occupied.Add(second);

            if (rocks.Count > target)
            {
                // Cilj je vedno sod, zato se to ne more zgoditi; varovalka za prihodnje spremembe.
                rocks.Remove(second);
                occupied.Remove(second);
                break;
            }
        }
    }
}
