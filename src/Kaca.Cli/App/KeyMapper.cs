using Kaca.Core.Game;

namespace Kaca.Cli.App;

/// <summary>Ukazi, ki jih igralna zanka razume iz tipkovnice.</summary>
public enum GameCommand
{
    None = 0,
    Up = 1,
    Down = 2,
    Left = 3,
    Right = 4,
    Pause = 5,
    Restart = 6,
    Back = 7,
    Confirm = 8,
    Quit = 9,
}

/// <summary>Čista preslikava tipk v ukaze igre; neznane tipke se ignorirajo.</summary>
public static class KeyMapper
{
    public static GameCommand Map(ConsoleKeyInfo key)
    {
        return key.Key switch
        {
            ConsoleKey.UpArrow or ConsoleKey.W => GameCommand.Up,
            ConsoleKey.DownArrow or ConsoleKey.S => GameCommand.Down,
            ConsoleKey.LeftArrow or ConsoleKey.A => GameCommand.Left,
            ConsoleKey.RightArrow or ConsoleKey.D => GameCommand.Right,
            ConsoleKey.P => GameCommand.Pause,
            ConsoleKey.R => GameCommand.Restart,
            ConsoleKey.Escape => GameCommand.Back,
            ConsoleKey.Enter => GameCommand.Confirm,
            ConsoleKey.Q => GameCommand.Quit,
            _ => GameCommand.None,
        };
    }

    public static bool TryGetDirection(GameCommand command, out Direction direction)
    {
        switch (command)
        {
            case GameCommand.Up:
                direction = Direction.Up;
                return true;
            case GameCommand.Down:
                direction = Direction.Down;
                return true;
            case GameCommand.Left:
                direction = Direction.Left;
                return true;
            case GameCommand.Right:
                direction = Direction.Right;
                return true;
            default:
                direction = default;
                return false;
        }
    }
}
