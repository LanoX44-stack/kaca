namespace Kaca.Core.Game;

/// <summary>Smer premikanja kače in drugih entitet.</summary>
public enum Direction
{
    Up = 0,
    Right = 1,
    Down = 2,
    Left = 3,
}

public static class DirectionRules
{
    public static (int Dx, int Dy) Vector(this Direction direction) => direction switch
    {
        Direction.Up => (0, -1),
        Direction.Right => (1, 0),
        Direction.Down => (0, 1),
        Direction.Left => (-1, 0),
        _ => throw new ArgumentOutOfRangeException(nameof(direction)),
    };

    public static Direction Opposite(this Direction direction) => direction switch
    {
        Direction.Up => Direction.Down,
        Direction.Right => Direction.Left,
        Direction.Down => Direction.Up,
        Direction.Left => Direction.Right,
        _ => throw new ArgumentOutOfRangeException(nameof(direction)),
    };

    public static bool WouldReverse(this Direction current, Direction next) => current.Opposite() == next;

    public static bool TryFromVector(int dx, int dy, out Direction direction)
    {
        switch (dx, dy)
        {
            case (0, -1):
                direction = Direction.Up;
                return true;
            case (1, 0):
                direction = Direction.Right;
                return true;
            case (0, 1):
                direction = Direction.Down;
                return true;
            case (-1, 0):
                direction = Direction.Left;
                return true;
            default:
                direction = default;
                return false;
        }
    }
}
