using System.Collections.Immutable;

namespace Kaca.Core.Levels;

/// <summary>Normativni katalog devetih stopenj.</summary>
public static class LevelCatalog
{
    public const int Count = 9;

    public static ImmutableArray<LevelDefinition> All { get; } =
    [
        new LevelDefinition(
            Number: 1,
            Id: "level-1",
            Name: "Mladi travnik",
            Width: 10,
            Height: 10,
            SpeedHz: 6,
            ApplesToWin: 6,
            Edge: EdgeBehavior.Wrap,
            Mechanics: MechanicSet.None,
            LayoutSeed: 1001),
        new LevelDefinition(
            Number: 2,
            Id: "level-2",
            Name: "Sadovnjak",
            Width: 12,
            Height: 12,
            SpeedHz: 7,
            ApplesToWin: 8,
            Edge: EdgeBehavior.Wrap,
            Mechanics: new MechanicSet(RockCount: 8),
            LayoutSeed: 1002),
        new LevelDefinition(
            Number: 3,
            Id: "level-3",
            Name: "Kameniti most",
            Width: 14,
            Height: 14,
            SpeedHz: 8,
            ApplesToWin: 10,
            Edge: EdgeBehavior.Solid,
            Mechanics: new MechanicSet(RockCount: 12),
            LayoutSeed: 1003),
        new LevelDefinition(
            Number: 4,
            Id: "level-4",
            Name: "Vrtinci",
            Width: 14,
            Height: 14,
            SpeedHz: 9,
            ApplesToWin: 11,
            Edge: EdgeBehavior.Solid,
            Mechanics: new MechanicSet(RockCount: 10, PortalPairs: 2),
            LayoutSeed: 1004),
        new LevelDefinition(
            Number: 5,
            Id: "level-5",
            Name: "Nočni gozd",
            Width: 16,
            Height: 16,
            SpeedHz: 10,
            ApplesToWin: 12,
            Edge: EdgeBehavior.Solid,
            Mechanics: new MechanicSet(RockCount: 14, Fog: true),
            LayoutSeed: 1005),
        new LevelDefinition(
            Number: 6,
            Id: "level-6",
            Name: "Ledena trdnjava",
            Width: 16,
            Height: 16,
            SpeedHz: 11,
            ApplesToWin: 14,
            Edge: EdgeBehavior.Solid,
            Mechanics: new MechanicSet(RockCount: 14, IceBlockCount: 5),
            LayoutSeed: 1006),
        new LevelDefinition(
            Number: 7,
            Id: "level-7",
            Name: "Ognjeni rudnik",
            Width: 18,
            Height: 18,
            SpeedHz: 12,
            ApplesToWin: 15,
            Edge: EdgeBehavior.Solid,
            Mechanics: new MechanicSet(RockCount: 16, FireVentCount: 3),
            LayoutSeed: 1007),
        new LevelDefinition(
            Number: 8,
            Id: "level-8",
            Name: "Kraljevi labirint",
            Width: 18,
            Height: 18,
            SpeedHz: 13,
            ApplesToWin: 16,
            Edge: EdgeBehavior.Solid,
            Mechanics: new MechanicSet(RockCount: 24, GuardLoopCount: 2),
            LayoutSeed: 1008),
        new LevelDefinition(
            Number: 9,
            Id: "level-9",
            Name: "Zmajev prestol",
            Width: 20,
            Height: 20,
            SpeedHz: 14,
            ApplesToWin: 21,
            Edge: EdgeBehavior.Solid,
            Mechanics: new MechanicSet(RockCount: 24, PortalPairs: 2, FireVentCount: 3, Dragon: true),
            LayoutSeed: 1009),
    ];

    static LevelCatalog()
    {
        if (All.Length != Count)
        {
            throw new InvalidOperationException($"Katalog mora vsebovati natanko {Count} stopenj.");
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < All.Length; i++)
        {
            var level = All[i];
            if (level.Number != i + 1)
            {
                throw new InvalidOperationException("Stopnje morajo biti oštevilčene zaporedoma od 1 do 9.");
            }

            if (!ids.Add(level.Id))
            {
                throw new InvalidOperationException($"Podvojen ID stopnje: {level.Id}");
            }
        }
    }

    public static LevelDefinition Get(int number)
    {
        if (number < 1 || number > Count)
        {
            throw new ArgumentOutOfRangeException(nameof(number), number, $"Stopnja mora biti med 1 in {Count}.");
        }

        return All[number - 1];
    }

    public static LevelDefinition? FindById(string id)
    {
        foreach (var level in All)
        {
            if (string.Equals(level.Id, id, StringComparison.Ordinal))
            {
                return level;
            }
        }

        return null;
    }
}
