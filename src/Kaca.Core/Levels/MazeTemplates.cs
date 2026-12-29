using System.Collections.Immutable;
using Kaca.Core.Game;

namespace Kaca.Core.Levels;

/// <summary>Fiksne predloge zemljevidov, ki niso odvisne od naključja.</summary>
public static class MazeTemplates
{
    public static ImmutableArray<string> Level8 { get; } =
    [
        "..................",
        "..................",
        "..........##......",
        ".........##.......",
        ".........##.......",
        "..................",
        "...........##.....",
        "..................",
        "..................",
        "............#.....",
        "............#..##.",
        "..................",
        "..##..............",
        "...........#......",
        "...........#......",
        "..........##......",
        "........#.....#...",
        ".##.....#.....#...",
    ];

    public static ImmutableArray<Position> Level8LoopA { get; } =
    [
        new(2, 2),
        new(3, 2),
        new(4, 2),
        new(5, 2),
        new(5, 3),
        new(5, 4),
        new(4, 4),
        new(3, 4),
        new(2, 4),
        new(2, 3),
    ];

    public static ImmutableArray<Position> Level8LoopB { get; } =
    [
        new(12, 13),
        new(13, 13),
        new(14, 13),
        new(15, 13),
        new(15, 14),
        new(15, 15),
        new(14, 15),
        new(13, 15),
        new(12, 15),
        new(12, 14),
    ];

    public static ImmutableHashSet<Position> Level8Rocks()
    {
        var rocks = ImmutableHashSet.CreateBuilder<Position>();
        for (var y = 0; y < Level8.Length; y++)
        {
            var row = Level8[y];
            for (var x = 0; x < row.Length; x++)
            {
                if (row[x] == '#')
                {
                    rocks.Add(new Position(x, y));
                }
            }
        }

        return rocks.ToImmutable();
    }

    public static ImmutableArray<GuardLoop> Level8GuardLoops { get; } =
    [
        new("A", Level8LoopA),
        new("B", Level8LoopB),
    ];
}
