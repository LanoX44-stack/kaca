using Kaca.Core.Game;
using Kaca.Core.Levels;

namespace Kaca.Core.Mechanics;

/// <summary>Faza ognjene odprtine znotraj 24-tickovnega cikla.&lt;/summary&gt;
public enum FireVentPhase
{
    Calm = 0,
    Warning = 1,
    Eruption = 2,
    Cooling = 3,
}

/// <summary>
/// Ognjene odprtine (stopnji 7 in 9). Faza je izključno funkcija <c>Tick mod 24</c>:
/// 0–13 mirno, 14–18 opozorilo, 19–21 izbruh (smrtonosno), 22–23 ohlajanje.
/// &lt;/summary&gt;
public static class FireVents
{
    public const int CycleLength = 24;
    public const int WarningStart = 14;
    public const int EruptionStart = 19;
    public const int EruptionEnd = 21;
    public const int CoolingStart = 22;

    public const string CalmGlyph = "·";
    public const string CalmGlyphAscii = "v";
    public const string WarningGlyph = "!";
    public const string EruptionGlyph = "▲";
    public const string EruptionGlyphAscii = "^";
    public const string CoolingGlyph = "·";
    public const string CoolingGlyphAscii = "v";

    public static int NormalizeTick(int tick) => ((tick % CycleLength) + CycleLength) % CycleLength;

    public static FireVentPhase Phase(int tick)
    {
        var phase = NormalizeTick(tick);
        return phase switch
        {
            <= 13 => FireVentPhase.Calm,
            <= 18 => FireVentPhase.Warning,
            <= 21 => FireVentPhase.Eruption,
            _ => FireVentPhase.Cooling,
        };
    }

    public static bool IsLethal(int tick) => Phase(tick) == FireVentPhase.Eruption;

    /// <summary>Število tickov do naslednje faze 19; med izbruhom vrne 0.&lt;/summary&gt;
    public static int TicksUntilEruption(int tick)
    {
        var phase = NormalizeTick(tick);
        if (phase <= 18)
        {
            return EruptionStart - phase;
        }

        if (phase <= 21)
        {
            return 0;
        }

        return CycleLength - phase + EruptionStart;
    }

    public static string DisplayGlyph(int tick, bool ascii)
    {
        return Phase(tick) switch
        {
            FireVentPhase.Calm => ascii ? CalmGlyphAscii : CalmGlyph,
            FireVentPhase.Warning => WarningGlyph,
            FireVentPhase.Eruption => ascii ? EruptionGlyphAscii : EruptionGlyph,
            _ => ascii ? CoolingGlyphAscii : CoolingGlyph,
        };
    }

    /// <summary>Ali je katerikoli segment kače na odprtini med izbruhom.&lt;/summary&gt;
    public static bool AnyVentOccupied(LevelLayout layout, IReadOnlyList<Position> snake, int tick)
    {
        if (layout.Vents.Count == 0 || !IsLethal(tick))
        {
            return false;
        }

        for (var i = 0; i < snake.Count; i++)
        {
            if (layout.Vents.Contains(snake[i]))
            {
                return true;
            }
        }

        return false;
    }
}
