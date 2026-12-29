using System.Collections.Immutable;
using Kaca.Core.Game;
using Kaca.Core.Levels;

namespace Kaca.Core.Mechanics;

/// <summary>
/// Pravila Zmaja (stopnja 9): dolžina 4, milost Speed, premik na vsak sodi tick po njej.
/// Pot do jabolka je najkrajša BFS pot z determinističnim vrstnim redom sosedov gor, desno, dol, levo.
/// &lt;/summary&gt;
public static class DragonAI
{
    public const int DefaultLength = 4;

    public static bool IsGraceActive(int tick, int speedHz) => tick <= speedHz;

    public static bool ShouldMove(int tick, int speedHz) => !IsGraceActive(tick, speedHz) && tick % 2 == 0;

    /// <summary>
    /// Vrne smer prvega koraka najkrajše poti od glave Zmaja do jabolka ali <c>null</c>, če poti ni
    /// oziroma jabolka ni. Oviro predstavljajo skale, portali, odprtine, segmenti kače igralca in lastni
    /// segmenti razen lastnega repa, ki se v tem koraku umakne.
    /// &lt;/summary&gt;
    public static Direction? ChooseStep(
        LevelDefinition definition,
        LevelLayout layout,
        IReadOnlyList<Position> dragonSegments,
        IReadOnlyList<Position> playerSnake,
        Position? apple)
    {
        if (apple is not { } target || dragonSegments.Count == 0)
        {
            return null;
        }

        var start = dragonSegments[0];
        if (start == target)
        {
            return null;
        }

        var blocked = new HashSet<Position>();
        if (layout.Rocks.Count > 0)
        {
            blocked.UnionWith(layout.Rocks);
        }

        if (layout.Vents.Count > 0)
        {
            blocked.UnionWith(layout.Vents);
        }

        if (!layout.Portals.IsDefaultOrEmpty)
        {
            foreach (var pair in layout.Portals)
            {
                blocked.Add(pair.A);
                blocked.Add(pair.B);
            }
        }

        for (var i = 0; i < playerSnake.Count; i++)
        {
            blocked.Add(playerSnake[i]);
        }

        // Lastni segmenti razen repa, ki se v tem koraku umakne.
        for (var i = 0; i < dragonSegments.Count - 1; i++)
        {
            blocked.Add(dragonSegments[i]);
        }

        var cameFrom = new Dictionary<Position, Position> { [start] = start };
        var queue = new Queue<Position>();
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var next in current.Neighbors())
            {
                if (!next.IsWithin(definition.Width, definition.Height)
                    || blocked.Contains(next)
                    || cameFrom.ContainsKey(next))
                {
                    continue;
                }

                cameFrom[next] = current;
                if (next == target)
                {
                    var step = next;
                    while (cameFrom[step] != start)
                    {
                        step = cameFrom[step];
                    }

                    return DirectionRules.TryFromVector(step.X - start.X, step.Y - start.Y, out var direction)
                        ? direction
                        : null;
                }

                queue.Enqueue(next);
            }
        }

        return null;
    }

    /// <summary>
    /// Premakne segmente Zmaja v dano smer: nova glava naprej, rep se skrajša, dolžina ostane enaka.
    /// &lt;/summary&gt;
    public static ImmutableArray<Position> Advance(ImmutableArray<Position> segments, Direction direction)
    {
        if (segments.IsDefaultOrEmpty)
        {
            return segments;
        }

        var builder = ImmutableArray.CreateBuilder<Position>(segments.Length);
        builder.Add(segments[0].Translate(direction));
        for (var i = 0; i < segments.Length - 1; i++)
        {
            builder.Add(segments[i]);
        }

        return builder.MoveToImmutable();
    }

    public static bool TouchesSnake(IReadOnlyList<Position> dragonSegments, IReadOnlyList<Position> snake)
    {
        for (var i = 0; i < dragonSegments.Count; i++)
        {
            for (var j = 0; j < snake.Count; j++)
            {
                if (dragonSegments[i] == snake[j])
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Preveri, ali glava kače zaseda kateri od segmentov Zmaja.&lt;/summary&gt;
    public static bool HeadTouchesDragon(IReadOnlyList<Position> dragonSegments, Position head)
    {
        for (var i = 0; i < dragonSegments.Count; i++)
        {
            if (dragonSegments[i] == head)
            {
                return true;
            }
        }

        return false;
    }
}
