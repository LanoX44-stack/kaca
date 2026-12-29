using System.Collections.Immutable;
using Kaca.Core.Levels;

namespace Kaca.Core.Game;

/// <summary>Stanje stražarja v posnetku; <paramref name="Index"/> je indeks člena zanke.</summary>
public sealed record GuardState(int Index, Position Position);

/// <summary>Zmajevi segmenti od glave do repa in trenutna smer.</summary>
public sealed record DragonState(ImmutableArray<Position> Segments, Direction Direction)
{
    public static DragonState Empty { get; } = new([], Direction.Right);

    public bool IsPresent => Segments.Length > 0;

    public Position Head => Segments[0];

    public Position Tail => Segments[^1];

    public int Length => Segments.Length;

    public bool Equals(DragonState? other)
    {
        return other is not null
            && Direction == other.Direction
            && Segments.SequenceEqual(other.Segments);
    }

    public override int GetHashCode() => HashCode.Combine((int)Direction, Segments.Length);
}

/// <summary>Nespremenljiv posnetek stanja za UI in teste.</summary>
public sealed record GameSnapshot
{
    public required int Tick { get; init; }

    public required LevelDefinition Definition { get; init; }

    public int LevelNumber => Definition.Number;

    public int SpeedHz => Definition.SpeedHz;

    public int ApplesToWin => Definition.ApplesToWin;

    public string LevelName => Definition.Name;

    public required GamePhase Phase { get; init; }

    public required ImmutableArray<Position> Snake { get; init; }

    public Position Head => Snake.IsDefaultOrEmpty ? default : Snake[0];

    public Position? Apple { get; init; }

    public required int ApplesEaten { get; init; }

    public required int Score { get; init; }

    public required ImmutableArray<GuardState> Guards { get; init; }

    public required DragonState Dragon { get; init; }

    public required LevelLayout Layout { get; init; }

    public DeathCause DeathCause { get; init; } = DeathCause.None;

    public ImmutableHashSet<Position> SeenStatic { get; init; } = ImmutableHashSet<Position>.Empty;

    public bool Equals(GameSnapshot? other)
    {
        return other is not null
            && Tick == other.Tick
            && Definition == other.Definition
            && Phase == other.Phase
            && Snake.SequenceEqual(other.Snake)
            && Apple == other.Apple
            && ApplesEaten == other.ApplesEaten
            && Score == other.Score
            && Guards.SequenceEqual(other.Guards)
            && Dragon == other.Dragon
            && Layout == other.Layout
            && DeathCause == other.DeathCause
            && SeenStatic.SetEquals(other.SeenStatic);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Tick);
        hash.Add(Definition);
        hash.Add(Phase);
        hash.Add(Snake.Length);
        hash.Add(Apple);
        hash.Add(ApplesEaten);
        hash.Add(Score);
        hash.Add(Guards.Length);
        hash.Add(Dragon);
        hash.Add(Layout);
        hash.Add(DeathCause);
        hash.Add(SeenStatic.Count);
        return hash.ToHashCode();
    }
}
