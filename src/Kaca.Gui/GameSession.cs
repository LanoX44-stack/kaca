using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Random;
using Kaca.Core.Skins;

namespace Kaca.Gui;

/// <summary>
/// En poskus stopnje v grafični različici. Uporablja isto deterministično jedro
/// (<see cref="GameEngine"/>) kot terminalska igra; čas napreduje po SpeedHz stopnje.
/// </summary>
public sealed class GameSession
{
    private readonly LevelDefinition _definition;
    private readonly LevelLayout _layout;
    private readonly int _seed;
    private readonly Queue<Direction> _turns = new(2);
    private GameEngine _engine;
    private double _accumulator;

    public GameSession(int level, int seed, SkinDefinition skin, int? bestScore)
    {
        ArgumentNullException.ThrowIfNull(skin);
        _definition = LevelCatalog.Get(level);
        _layout = LevelBuilder.Build(_definition);
        _seed = seed;
        Skin = skin;
        BestScore = bestScore;
        _engine = CreateEngine();
    }

    public SkinDefinition Skin { get; }

    public int? BestScore { get; }

    public GameSnapshot Snapshot => _engine.Snapshot;

    public bool Paused { get; private set; }

    public double TickInterval => 1.0 / Math.Max(1, _definition.SpeedHz);

    public double TickProgress => Math.Clamp(_accumulator / TickInterval, 0, 1);

    public bool TryQueueDirection(Direction direction)
    {
        if (Paused || Snapshot.Phase != GamePhase.Playing || _turns.Count >= 2)
        {
            return false;
        }

        var reference = _turns.Count > 0 ? _turns.Last() : CurrentDirection();
        if (direction == reference || reference.WouldReverse(direction))
        {
            return false;
        }

        _turns.Enqueue(direction);
        return true;
    }

    public void TogglePause()
    {
        if (Snapshot.Phase != GamePhase.Playing)
        {
            return;
        }

        Paused = !Paused;
        _turns.Clear();
        _accumulator = 0;
    }

    public void Restart()
    {
        if (!Paused && Snapshot.Phase != GamePhase.GameOver)
        {
            return;
        }

        _engine = CreateEngine();
        _turns.Clear();
        Paused = false;
        _accumulator = 0;
    }

    /// <summary>Napreduje čas in po potrebi izvede največ dva ticka (enako kot CLI zanka).</summary>
    public void Advance(double deltaSeconds, out bool completed)
    {
        completed = false;
        if (Paused)
        {
            return;
        }

        var phase = Snapshot.Phase;
        if (phase != GamePhase.Playing)
        {
            completed = phase == GamePhase.LevelCompleted;
            return;
        }

        _accumulator += Math.Clamp(deltaSeconds, 0, 0.25);
        var catchUp = 0;
        var interval = TickInterval;
        while (_accumulator >= interval && catchUp < 2 && Snapshot.Phase == GamePhase.Playing)
        {
            var turn = _turns.Count > 0 ? _turns.Dequeue() : (Direction?)null;
            _engine.Step(turn is { } direction ? GameInput.TurnTo(direction) : GameInput.None);
            _accumulator -= interval;
            catchUp++;
        }

        if (Snapshot.Phase == GamePhase.Playing && _accumulator >= interval)
        {
            _accumulator = 0;
        }

        completed = Snapshot.Phase == GamePhase.LevelCompleted;
    }

    private GameEngine CreateEngine()
    {
        return new GameEngine(_definition, _layout, new SeededRandomSource(_seed));
    }

    private Direction CurrentDirection()
    {
        var snake = Snapshot.Snake;
        if (snake.Length >= 2)
        {
            var (dx, dy) = DirectionBetween(snake[1], snake[0]);
            if (DirectionRules.TryFromVector(dx, dy, out var direction))
            {
                return direction;
            }
        }

        return Direction.Right;
    }

    private (int Dx, int Dy) DirectionBetween(Position from, Position to)
    {
        var dx = to.X - from.X;
        var dy = to.Y - from.Y;
        if (_definition.Edge == EdgeBehavior.Wrap)
        {
            if (dx > 1)
            {
                dx -= _definition.Width;
            }
            else if (dx < -1)
            {
                dx += _definition.Width;
            }

            if (dy > 1)
            {
                dy -= _definition.Height;
            }
            else if (dy < -1)
            {
                dy += _definition.Height;
            }
        }

        return (Math.Sign(dx), Math.Sign(dy));
    }
}
