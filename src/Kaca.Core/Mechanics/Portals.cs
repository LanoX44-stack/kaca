using Kaca.Core.Game;
using Kaca.Core.Levels;

namespace Kaca.Core.Mechanics;

/// <summary>Rezultat razrešitve portala po enem koraku glave.&lt;/summary&gt;
public readonly record struct PortalMoveResult(Position FinalHead, bool Blocked, bool Teleported);

/// <summary>Pravila portalov (stopnji 4 in 9). Portal učinkuje le na glavo in le enkrat na korak.&lt;/summary&gt;
public static class Portals
{
    public static PortalPair? FindPair(LevelLayout layout, Position cell)
    {
        if (layout.Portals.IsDefaultOrEmpty)
        {
            return null;
        }

        foreach (var pair in layout.Portals)
        {
            if (pair.Contains(cell))
            {
                return pair;
            }
        }

        return null;
    }

    public static bool IsPortalCell(LevelLayout layout, Position cell) => FindPair(layout, cell) is not null;

    /// <summary>
    /// Razreši prehod skozi portal, potem ko je glava naredila en poljski korak na <paramref name="enteredCell"/>.
    /// <paramref name="snakeAfterStep"/> so segmenti kače po tem koraku (glava na indeksu 0, rep že odstranjen, če se je umaknil).
    /// Če je partnersko polje zasedeno s katerimkoli segmentom, je to trk <see cref="DeathCause.PortalBlocked"/>.
    /// &lt;/summary&gt;
    public static PortalMoveResult ResolveMove(
        LevelLayout layout,
        Position enteredCell,
        IReadOnlyList<Position> snakeAfterStep)
    {
        var pair = FindPair(layout, enteredCell);
        if (pair is null)
        {
            return new PortalMoveResult(enteredCell, false, false);
        }

        var partner = pair.PartnerOf(enteredCell);
        for (var i = 0; i < snakeAfterStep.Count; i++)
        {
            if (snakeAfterStep[i] == partner)
            {
                return new PortalMoveResult(enteredCell, true, false);
            }
        }

        return new PortalMoveResult(partner, false, true);
    }

    /// <summary>Preveri samo zasedenost partnerskega polja z segmenti kače (brez samega prehoda).&lt;/summary&gt;
    public static bool WouldTeleport(LevelLayout layout, Position enteredCell) => IsPortalCell(layout, enteredCell);
}
