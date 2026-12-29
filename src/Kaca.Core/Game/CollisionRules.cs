using Kaca.Core.Levels;

namespace Kaca.Core.Game;

/// <summary>Čista pravila trkov, ki jih uporabljajo eno-poljski premiki in mehanike.</summary>
public static class CollisionRules
{
    public static bool IsOutside(Position position, LevelDefinition definition)
    {
        return position.X < 0 || position.Y < 0 || position.X >= definition.Width || position.Y >= definition.Height;
    }

    /// <summary>Preslika polje čez robove, če stopnja ovija; sicer vrne polje nespremenjeno.</summary>
    public static Position WrapIfNeeded(Position position, LevelDefinition definition)
    {
        if (definition.Edge != EdgeBehavior.Wrap)
        {
            return position;
        }

        var x = ((position.X % definition.Width) + definition.Width) % definition.Width;
        var y = ((position.Y % definition.Height) + definition.Height) % definition.Height;
        return new Position(x, y);
    }

    /// <summary>Ali polje zaseda kateri od segmentov kače, pri čemer se rep, ki se umika, ne šteje.</summary>
    public static bool OccupiesSnake(Position position, IReadOnlyList<Position> snake, bool tailMoves)
    {
        var count = tailMoves ? snake.Count - 1 : snake.Count;
        for (var i = 0; i < count; i++)
        {
            if (snake[i] == position)
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsRock(Position position, LevelLayout layout) => layout.Rocks.Contains(position);

    /// <summary>Vrne vzrok trka za ciljno polje ali <see cref="DeathCause.None"/>, če je premik varen.</summary>
    public static DeathCause CheckMove(
        Position target,
        LevelDefinition definition,
        LevelLayout layout,
        IReadOnlyList<Position> snake,
        bool tailMoves)
    {
        if (IsOutside(target, definition))
        {
            return DeathCause.Wall;
        }

        if (IsRock(target, layout))
        {
            return DeathCause.Rock;
        }

        if (OccupiesSnake(target, snake, tailMoves))
        {
            return DeathCause.Self;
        }

        return DeathCause.None;
    }
}
