using System.Collections.Immutable;

namespace Kaca.Core.Game;

/// <summary>Polje na mreži; koordinati sta 0-indeksirani, (0,0) je zgoraj levo.</summary>
public readonly record struct Position(int X, int Y)
{
    public Position Translate(Direction direction)
    {
        var (dx, dy) = direction.Vector();
        return new Position(X + dx, Y + dy);
    }

    public int ManhattanDistance(Position other) => Math.Abs(X - other.X) + Math.Abs(Y - other.Y);

    public bool IsWithin(int width, int height) => X >= 0 && Y >= 0 && X < width && Y < height;

    /// <summary>Sosedi v normativnem vrstnem redu: gor, desno, dol, levo.</summary>
    public ImmutableArray<Position> Neighbors()
    {
        return
        [
            new Position(X, Y - 1),
            new Position(X + 1, Y),
            new Position(X, Y + 1),
            new Position(X - 1, Y),
        ];
    }
}
