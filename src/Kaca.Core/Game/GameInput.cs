namespace Kaca.Core.Game;

/// <summary>Vnos v enem koraku igre. Jedro uporabi le <see cref="Turn"/>; ostalo obravnava igralna zanka.</summary>
public readonly record struct GameInput(
    Direction? Turn = null,
    bool Pause = false,
    bool Restart = false,
    bool Quit = false)
{
    public static GameInput None => default;

    public static GameInput TurnTo(Direction direction) => new(Turn: direction);
}
