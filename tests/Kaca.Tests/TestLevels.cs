using System.Collections.Immutable;
using Kaca.Core.Game;
using Kaca.Core.Levels;

namespace Kaca.Tests;

internal static class TestLevels
{
    public static LevelDefinition Definition(
        int number = 1,
        int width = 10,
        int height = 10,
        int speedHz = 4,
        int applesToWin = 5,
        EdgeBehavior edge = EdgeBehavior.Wrap,
        MechanicSet? mechanics = null,
        int? layoutSeed = null)
    {
        return new LevelDefinition(
            number,
            $"level-{number}",
            $"Testna stopnja {number}",
            width,
            height,
            speedHz,
            applesToWin,
            edge,
            mechanics ?? MechanicSet.None,
            layoutSeed ?? 1000 + number);
    }

    public static LevelLayout Layout(params Position[] snake)
    {
        return new LevelLayout { StartSnake = snake.ToImmutableArray() };
    }

    public static LevelLayout BuildLayout(
        Position[]? startSnake = null,
        Position[]? rocks = null,
        PortalPair[]? portals = null,
        Position[]? ice = null,
        Position[]? vents = null,
        GuardLoop[]? guardLoops = null,
        Position[]? dragonStart = null,
        Position[]? foodBlocked = null)
    {
        return new LevelLayout
        {
            StartSnake = (startSnake ?? []).ToImmutableArray(),
            Rocks = (rocks ?? []).ToImmutableHashSet(),
            Portals = (portals ?? []).ToImmutableArray(),
            IceTiles = (ice ?? []).ToImmutableHashSet(),
            Vents = (vents ?? []).ToImmutableHashSet(),
            GuardLoops = (guardLoops ?? []).ToImmutableArray(),
            DragonStart = (dragonStart ?? []).ToImmutableArray(),
            FoodBlocked = (foodBlocked ?? []).ToImmutableHashSet(),
        };
    }

    public static GameState State(
        LevelDefinition definition,
        LevelLayout? layout = null,
        Position? apple = null,
        Direction direction = Direction.Right,
        Position[]? snake = null,
        int applesEaten = 0,
        int score = 0,
        int tick = 0,
        GuardState[]? guards = null,
        DragonState? dragon = null)
    {
        layout ??= Layout(new Position(5, 5), new Position(4, 5), new Position(3, 5));
        return new GameState
        {
            Definition = definition,
            Layout = layout,
            Tick = tick,
            Phase = GamePhase.Playing,
            Snake = (snake ?? layout.StartSnake.ToArray()).ToList(),
            Direction = direction,
            Apple = apple,
            FirstAppleSpawned = true,
            ApplesEaten = applesEaten,
            Score = score,
            Guards = guards is null ? [] : [.. guards],
            Dragon = dragon ?? DragonState.Empty,
        };
    }
}
