using System.Collections.Immutable;
using Kaca.Core.Game;

namespace Kaca.Core.Levels;

/// <summary>Par portalov z oznako para (A ali B).</summary>
public sealed record PortalPair(char Label, Position A, Position B)
{
    public bool Contains(Position position) => position == A || position == B;

    public Position PartnerOf(Position position)
    {
        if (position == A)
        {
            return B;
        }

        if (position == B)
        {
            return A;
        }

        throw new ArgumentException("Polje ni del tega para portalov.", nameof(position));
    }
}

/// <summary>Zaporedje polj, po katerih patruljira stražar.</summary>
public sealed record GuardLoop(string Id, ImmutableArray<Position> Cells)
{
    public bool Equals(GuardLoop? other)
    {
        return other is not null
            && string.Equals(Id, other.Id, StringComparison.Ordinal)
            && Cells.SequenceEqual(other.Cells);
    }

    public override int GetHashCode() => HashCode.Combine(Id, Cells.Length);
}

/// <summary>Deterministično zgrajena postavitev stopnje.</summary>
public sealed record LevelLayout
{
    public ImmutableHashSet<Position> Rocks { get; init; } = ImmutableHashSet<Position>.Empty;

    public ImmutableArray<PortalPair> Portals { get; init; } = [];

    public ImmutableHashSet<Position> IceTiles { get; init; } = ImmutableHashSet<Position>.Empty;

    public ImmutableHashSet<Position> Vents { get; init; } = ImmutableHashSet<Position>.Empty;

    public ImmutableArray<GuardLoop> GuardLoops { get; init; } = [];

    /// <summary>Segmenti Zmaja od glave do repa; prazno, če stopnja nima Zmaja.</summary>
    public ImmutableArray<Position> DragonStart { get; init; } = [];

    /// <summary>Polja, na katera se jabolko ne sme postaviti.</summary>
    public ImmutableHashSet<Position> FoodBlocked { get; init; } = ImmutableHashSet<Position>.Empty;

    /// <summary>Začetni segmenti kače od glave do repa.</summary>
    public ImmutableArray<Position> StartSnake { get; init; } = [];

    public static LevelLayout Empty { get; } = new();

    public bool Equals(LevelLayout? other)
    {
        return other is not null
            && Rocks.SetEquals(other.Rocks)
            && Portals.SequenceEqual(other.Portals)
            && IceTiles.SetEquals(other.IceTiles)
            && Vents.SetEquals(other.Vents)
            && GuardLoops.SequenceEqual(other.GuardLoops)
            && DragonStart.SequenceEqual(other.DragonStart)
            && FoodBlocked.SetEquals(other.FoodBlocked)
            && StartSnake.SequenceEqual(other.StartSnake);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(
            Rocks.Count,
            Portals.Length,
            IceTiles.Count,
            Vents.Count,
            GuardLoops.Length,
            DragonStart.Length,
            FoodBlocked.Count,
            StartSnake.Length);
    }
}
