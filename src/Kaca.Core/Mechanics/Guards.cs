using Kaca.Core.Game;
using Kaca.Core.Levels;

namespace Kaca.Core.Mechanics;

/// <summary>Pravila stražarjev (stopnja 8): milost 2 × Speed in premik na vsak lihi tick po njej.&lt;/summary&gt;
public static class Guards
{
    public const int GraceSpeedMultiplier = 2;

    public static bool IsGraceActive(int tick, int speedHz) => tick <= GraceSpeedMultiplier * speedHz;

    public static bool ShouldMove(int tick, int speedHz) => !IsGraceActive(tick, speedHz) && tick % 2 == 1;

    public static List<GuardState> CreateInitial(LevelLayout layout)
    {
        var guards = new List<GuardState>();
        if (layout.GuardLoops.IsDefaultOrEmpty)
        {
            return guards;
        }

        for (var i = 0; i < layout.GuardLoops.Length; i++)
        {
            var loop = layout.GuardLoops[i];
            if (!loop.Cells.IsDefaultOrEmpty)
            {
                guards.Add(new GuardState(0, loop.Cells[0]));
            }
        }

        return guards;
    }

    /// <summary>Premakne stražarja na naslednji člen zanke (ciklično) in vrne novo stanje.&lt;/summary&gt;
    public static GuardState Advance(GuardState guard, GuardLoop loop)
    {
        var next = (guard.Index + 1) % loop.Cells.Length;
        return new GuardState(next, loop.Cells[next]);
    }

    public static bool HeadCollidesWithGuard(IReadOnlyList<GuardState> guards, Position head)
    {
        for (var i = 0; i < guards.Count; i++)
        {
            if (guards[i].Position == head)
            {
                return true;
            }
        }

        return false;
    }

    public static bool CollidesWithSnake(IReadOnlyList<GuardState> guards, IReadOnlyList<Position> snake)
    {
        for (var i = 0; i < guards.Count; i++)
        {
            for (var j = 0; j < snake.Count; j++)
            {
                if (guards[i].Position == snake[j])
                {
                    return true;
                }
            }
        }

        return false;
    }
}
