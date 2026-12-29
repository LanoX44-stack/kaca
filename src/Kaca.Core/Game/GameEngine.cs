using System.Collections.Immutable;
using Kaca.Core.Levels;
using Kaca.Core.Random;

namespace Kaca.Core.Game;

/// <summary>Deterministično jedro igre. En klic <see cref="Step"/> obdela natanko en tick.</summary>
public sealed class GameEngine
{
    private readonly IRandomSource _random;
    private readonly List<GameEvent> _events = [];
    private GameState _state;

    public GameEngine(LevelDefinition definition, LevelLayout layout, IRandomSource random)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(random);

        _random = random;
        _state = CreateInitialState(definition, layout);
        EnsureApple();
    }

    public GameSnapshot Snapshot => ToSnapshot();

    /// <summary>Zamenja notranje stanje (za ponovni zagon ali testne scenarije) in vrne posnetek.</summary>
    public GameSnapshot Reset(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        _events.Clear();
        _state = state;
        return ToSnapshot();
    }

    /// <summary>Doda smer v čakalno vrsto (največ 2). Zavrne 180° obrat in ponovitev zadnje smeri.</summary>
    public bool EnqueueTurn(Direction direction)
    {
        if (_state.Phase != GamePhase.Playing || _state.PendingTurns.Count >= 2)
        {
            return false;
        }

        var reference = _state.PendingTurns.Count > 0 ? _state.PendingTurns.Last() : _state.Direction;
        if (direction == reference || reference.WouldReverse(direction))
        {
            return false;
        }

        _state.PendingTurns.Enqueue(direction);
        return true;
    }

    public GameStepResult Step(GameInput input)
    {
        _events.Clear();

        if (_state.Phase != GamePhase.Playing)
        {
            return GameStepResult.NoOp(ToSnapshot());
        }

        _state.Tick++;

        if (input.Turn is { } turn)
        {
            EnqueueTurn(turn);
        }

        if (_state.PendingTurns.Count > 0)
        {
            _state.Direction = _state.PendingTurns.Dequeue();
        }

        MovePlayerOneCell(_state.Direction);

        if (_state.Phase != GamePhase.Playing)
        {
            return EmitAndSnapshot();
        }

        MoveGuardsIfDue();
        MoveDragonIfDue();
        ResolveFireAndHazards();
        EnsureApple();
        return EmitAndSnapshot();
    }

    private GameState CreateInitialState(LevelDefinition definition, LevelLayout layout)
    {
        var startSnake = layout.StartSnake.IsDefaultOrEmpty
            ? CreateDefaultSnake(definition)
            : layout.StartSnake;

        var guards = new List<GuardState>();
        if (!layout.GuardLoops.IsDefaultOrEmpty)
        {
            for (var i = 0; i < layout.GuardLoops.Length; i++)
            {
                var loop = layout.GuardLoops[i];
                if (!loop.Cells.IsDefaultOrEmpty)
                {
                    guards.Add(new GuardState(0, loop.Cells[0]));
                }
            }
        }

        var dragon = layout.DragonStart.IsDefaultOrEmpty
            ? DragonState.Empty
            : new DragonState(layout.DragonStart, Direction.Left);

        return new GameState
        {
            Definition = definition,
            Layout = layout,
            Snake = startSnake.ToList(),
            Direction = Direction.Right,
            Guards = guards,
            Dragon = dragon,
        };
    }

    private static ImmutableArray<Position> CreateDefaultSnake(LevelDefinition definition)
    {
        var head = new Position(definition.Width / 2, definition.Height / 2);
        return [head, head.Translate(Direction.Left), head.Translate(Direction.Left).Translate(Direction.Left)];
    }

    /// <summary>Premakne kačo za eno polje v dani smeri; ob jabolku takoj posodobi rast, točke in dogodke.</summary>
    private bool MovePlayerOneCell(Direction direction)
    {
        var target = _state.Snake[0].Translate(direction);
        if (_state.Definition.Edge == EdgeBehavior.Wrap)
        {
            target = CollisionRules.WrapIfNeeded(target, _state.Definition);
        }

        if (CollisionRules.IsOutside(target, _state.Definition))
        {
            Die(DeathCause.Wall);
            return false;
        }

        if (CollisionRules.IsRock(target, _state.Layout))
        {
            Die(DeathCause.Rock);
            return false;
        }

        var willEat = _state.Apple == target;
        var tailMoves = !willEat;

        if (CollisionRules.OccupiesSnake(target, _state.Snake, tailMoves))
        {
            Die(DeathCause.Self);
            return false;
        }

        _state.Snake.Insert(0, target);
        if (!willEat)
        {
            _state.Snake.RemoveAt(_state.Snake.Count - 1);
        }
        else
        {
            ResolveApple();
        }

        return true;
    }

    private void ResolveApple()
    {
        var levelNumber = _state.Definition.Number;
        _state.Apple = null;
        _state.ApplesEaten++;
        _state.Score += 10 * levelNumber;
        _events.Add(new AppleEaten(_state.Snake[0], _state.ApplesEaten, _state.Score));

        if (_state.ApplesEaten >= _state.Definition.ApplesToWin)
        {
            var bonus = 50 * levelNumber;
            _state.Score += bonus;
            _state.Phase = GamePhase.LevelCompleted;
            _events.Add(new LevelCompleted(levelNumber, _state.Score, bonus));
        }
    }

    private void Die(DeathCause cause)
    {
        _state.Phase = GamePhase.GameOver;
        _state.DeathCause = cause;
        _events.Add(new SnakeDied(cause, _state.Snake[0]));
    }

    /// <summary>Poskrbi, da je na mreži natanko eno jabolko, če je igra še v teku.</summary>
    private void EnsureApple()
    {
        if (_state.Phase != GamePhase.Playing || _state.Apple is not null)
        {
            return;
        }

        var definition = _state.Definition;
        var isFirstApple = !_state.FirstAppleSpawned;
        var valid = new List<Position>();
        var preferred = new List<Position>();
        var center = new Position(definition.Width / 2, definition.Height / 2);
        var head = _state.Snake[0];

        for (var y = 0; y < definition.Height; y++)
        {
            for (var x = 0; x < definition.Width; x++)
            {
                var position = new Position(x, y);
                if (!IsValidFoodPosition(position, definition, isFirstApple, center))
                {
                    continue;
                }

                valid.Add(position);
                if (position.ManhattanDistance(head) >= 3)
                {
                    preferred.Add(position);
                }
            }
        }

        var pool = preferred.Count > 0 ? preferred : valid;
        if (pool.Count == 0)
        {
            return;
        }

        var chosen = pool[_random.NextInt(0, pool.Count)];
        _state.Apple = chosen;
        _state.FirstAppleSpawned = true;
        _events.Add(new FoodSpawned(chosen));
    }

    private bool IsValidFoodPosition(
        Position position,
        LevelDefinition definition,
        bool isFirstApple,
        Position startCenter)
    {
        if (!position.IsWithin(definition.Width, definition.Height))
        {
            return false;
        }

        if (_state.Layout.Rocks.Contains(position)
            || _state.Layout.FoodBlocked.Contains(position)
            || _state.Snake.Contains(position)
            || position == _state.Apple
            || DragonOccupies(position))
        {
            return false;
        }

        if (UsesFireVents && _state.Layout.Vents.Contains(position))
        {
            return false;
        }

        if (isFirstApple
            && Math.Abs(position.X - startCenter.X) <= 2
            && Math.Abs(position.Y - startCenter.Y) <= 2)
        {
            return false;
        }

        return true;
    }

    private bool UsesFireVents => _state.Definition.Mechanics.HasFireVents;

    private bool DragonOccupies(Position position)
    {
        if (!_state.Dragon.IsPresent)
        {
            return false;
        }

        foreach (var segment in _state.Dragon.Segments)
        {
            if (segment == position)
            {
                return true;
            }
        }

        return false;
    }

    // Mehanike, ki jih priklopijo kasnejše karte (ep-levels).
    private void MoveGuardsIfDue()
    {
    }

    private void MoveDragonIfDue()
    {
    }

    private void ResolveFireAndHazards()
    {
    }

    private GameStepResult EmitAndSnapshot()
    {
        var snapshot = ToSnapshot();
        var events = _events.ToImmutableArray();
        return new GameStepResult(snapshot, events);
    }

    private GameSnapshot ToSnapshot()
    {
        return new GameSnapshot
        {
            Tick = _state.Tick,
            Definition = _state.Definition,
            Phase = _state.Phase,
            Snake = _state.Snake.ToImmutableArray(),
            Apple = _state.Apple,
            ApplesEaten = _state.ApplesEaten,
            Score = _state.Score,
            Guards = _state.Guards.ToImmutableArray(),
            Dragon = _state.Dragon,
            Layout = _state.Layout,
            DeathCause = _state.DeathCause,
            SeenStatic = _state.SeenStatic.ToImmutableHashSet(),
        };
    }
}
