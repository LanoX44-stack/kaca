using Kaca.Core.Game;
using Kaca.Core.Levels;

namespace Kaca.Core.Mechanics;

/// <summary>Vidnost posameznega polja za izris.&lt;/summary&gt;
public enum CellVisibility
{
    Lit = 0,
    Remembered = 1,
    Hidden = 2,
}

/// <summary>
/// Megla stopnje 5. Vidno območje so vsa polja z Manhattan razdaljo &lt;= 4 od glave.
/// Statična terra (skale) se spomni, ko je bila kdaj znotraj vidnega območja. Megla ne vpliva na pravila igre.
/// &lt;/summary&gt;
public sealed class FogOfWar
{
    public const int VisionRadius = 4;

    private readonly HashSet<Position> _seenStatic = [];

    public IReadOnlySet<Position> SeenStatic => _seenStatic;

    public static bool IsWithinVision(Position cell, Position head) => cell.ManhattanDistance(head) <= VisionRadius;

    /// <summary>Zabeleži statično terro, ki je trenutno v vidnem območju glave.&lt;/summary&gt;
    public void Update(Position head, LevelLayout layout)
    {
        if (layout.Rocks.Count == 0)
        {
            return;
        }

        foreach (var rock in layout.Rocks)
        {
            if (IsWithinVision(rock, head))
            {
                _seenStatic.Add(rock);
            }
        }
    }

    public void Clear() => _seenStatic.Clear();

    public CellVisibility Classify(Position cell, Position head, bool fogEnabled) =>
        Classify(cell, head, _seenStatic, fogEnabled);

    public static CellVisibility Classify(
        Position cell,
        Position head,
        IReadOnlySet<Position> seenStatic,
        bool fogEnabled)
    {
        if (!fogEnabled)
        {
            return CellVisibility.Lit;
        }

        if (IsWithinVision(cell, head))
        {
            return CellVisibility.Lit;
        }

        return seenStatic.Contains(cell) ? CellVisibility.Remembered : CellVisibility.Hidden;
    }
}
