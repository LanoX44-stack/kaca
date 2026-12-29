using System.Collections.Immutable;
using Kaca.Core.Levels;
using Kaca.Core.Mechanics;
using Kaca.Core.Random;

namespace Kaca.Core.Game;

/// <summary>Deterministično jedro igre. En klic <see cref="Step"/> obdela natanko en tick.&lt;/summary&gt;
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
        UpdateFogIfEnabled();
        EnsureApple();
    }

    public GameSnapshot Snapshot => ToSnapshot();

    /// <summary>Zamenja notranje stanje (za ponovni zagon ali testne scenarije) in vrne posnetek.&lt;/summary&gt;
    public GameSnapshot Reset(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        _events.Clear();
        _state = state;

        if (_state.Snake.Count == 0 && !_state.Layout.StartSnake.IsDefaultOrEmpty)
        {
            _state.Snake = _state.Layout.StartSnake.ToList();
        }

        if (_state.Guards.Count == 0 && !_state.Layout.GuardLoops.IsDefaultOrEmpty)
        {
            _state.Guards = Guards.CreateInitial(_state.Layout);
        }

        if (!_state.Dragon.IsPresent && !_state.Layout.DragonStart.IsDefaultOrEmpty)
        {
            _state.Dragon = new DragonState(_state.Layout.DragonStart, Direction.Left);
        }

        _state.Fog.Clear();
        UpdateFogIfEnabled();
        return ToSnapshot();
    }

    /// <summary>Doda smer v čakalno vrsto (največ 2). Zavrne 180° obrat in ponovitev zadnje smeri.&lt;/summary&gt;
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

        // (1) Nov tick; faza nevarnosti se izračuna iz novega Ticka.
        _state.Tick++;

        // (2) Uveljavitev vnosa smeri.
        if (input.Turn is { } turn)
        {
            EnqueueTurn(turn);
        }

        if (_state.PendingTurns.Count > 0)
        {
            _state.Direction = _state.PendingTurns.Dequeue();
        }

        // (3) Premik igralca: en korak ali dva, če se tick začne z glavo na ledu.
        var slide = _state.Definition.Mechanics.HasIce
            && IceTiles.ShouldSlide(_state.Layout, _state.Snake[0]);
        MovePlayerOneCell(_state.Direction);
        if (_state.Phase == GamePhase.Playing && slide)
        {
            MovePlayerOneCell(_state.Direction);
        }

        // (4) Trki igralca z glavo stražarja oziroma Zmajem.
        if (_state.Phase == GamePhase.Playing)
        {
            CheckPlayerHeadAgainstHazards();
        }

        // (5) Dokončanost stopnje (takoj brez nadaljnjih korakov tega ticka).
        if (_state.Phase != GamePhase.Playing)
        {
            return EmitAndSnapshot();
        }

        // (6) Premik stražarjev in trk z njimi.
        MoveGuardsIfDue();
        if (_state.Phase != GamePhase.Playing)
        {
            return EmitAndSnapshot();
        }

        // (7) Premik Zmaja in trk z njim.
        MoveDragonIfDue();
        if (_state.Phase != GamePhase.Playing)
        {
            return EmitAndSnapshot();
        }

        // (8) Ogenj ognjenih odprtin.
        if (FireVents.AnyVentOccupied(_state.Layout, _state.Snake, _state.Tick))
        {
            Die(DeathCause.FireVent);
            return EmitAndSnapshot();
        }

        // (9) Morebitno novo jabolko.
        EnsureApple();

        // (10) Dogodki in nov posnetek.
        return EmitAndSnapshot();
    }

    private GameState CreateInitialState(LevelDefinition definition, LevelLayout layout)
    {
        var startSnake = layout.StartSnake.IsDefaultOrEmpty
            ? CreateDefaultSnake(definition)
            : layout.StartSnake;

        var dragon = layout.DragonStart.IsDefaultOrEmpty
            ? DragonState.Empty
            : new DragonState(layout.DragonStart, Direction.Left);

        return new GameState
        {
            Definition = definition,
            Layout = layout,
            Snake = startSnake.ToList(),
            Direction = Direction.Right,
            Guards = Guards.CreateInitial(layout),
            Dragon = dragon,
        };
    }

    private static ImmutableArray<Position> CreateDefaultSnake(LevelDefinition definition)
    {
        var head = new Position(definition.Width / 2, definition.Height / 2);
        return [head, head.Translate(Direction.Left), head.Translate(Direction.Left).Translate(Direction.Left)];
    }

    /// <summary>
    /// En eno-poljski premik glave: trki (rob, skala, telo), jed jabolka z rastjo in točkami,
    /// portal (največ enkrat na korak) ter dokončanje stopnje ob zadnjem jabolku.
    /// &lt;/summary&gt;
    private void MovePlayerOneCell(Direction direction)
    {
        var target = _state.Snake[0].Translate(direction);
        if (_state.Definition.Edge == EdgeBehavior.Wrap)
        {
            target = CollisionRules.WrapIfNeeded(target, _state.Definition);
        }

        if (CollisionRules.IsOutside(target, _state.Definition))
        {
            Die(DeathCause.Wall);
            return;
        }

        if (CollisionRules.IsRock(target, _state.Layout))
        {
            Die(DeathCause.Rock);
            return;
        }

        var willEat = _state.Apple == target;
        var tailMoves = !willEat;

        if (CollisionRules.OccupiesSnake(target, _state.Snake, tailMoves))
        {
            Die(DeathCause.Self);
            return;
        }

        _state.Snake.Insert(0, target);
        if (willEat)
        {
            ResolveApple();
        }
        else
        {
            _state.Snake.RemoveAt(_state.Snake.Count - 1);
        }

        // Portal se razreši le, če poskus še teče; če je ravno pojedel zadnje jabolko, je konec stopnje.
        if (_state.Phase == GamePhase.Playing)
        {
            var portal = Portals.ResolveMove(_state.Layout, target, _state.Snake);
            if (portal.Blocked)
            {
                Die(DeathCause.PortalBlocked);
                return;
            }

            if (portal.Teleported)
            {
                _state.Snake[0] = portal.FinalHead;
            }
        }

        UpdateFogIfEnabled();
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

    private void CheckPlayerHeadAgainstHazards()
    {
        var head = _state.Snake[0];
        if (Guards.HeadCollidesWithGuard(_state.Guards, head))
        {
            Die(DeathCause.GuardCollision);
            return;
        }

        if (_state.Dragon.IsPresent && DragonAI.HeadTouchesDragon(_state.Dragon.Segments, head))
        {
            Die(DeathCause.DragonCollision);
        }
    }

    private void MoveGuardsIfDue()
    {
        if (_state.Guards.Count == 0 || _state.Layout.GuardLoops.IsDefaultOrEmpty)
        {
            return;
        }

        if (!Guards.ShouldMove(_state.Tick, _state.Definition.SpeedHz))
        {
            return;
        }

        var loops = _state.Layout.GuardLoops;
        for (var i = 0; i < _state.Guards.Count && i < loops.Length; i++)
        {
            _state.Guards[i] = Guards.Advance(_state.Guards[i], loops[i]);
        }

        if (Guards.CollidesWithSnake(_state.Guards, _state.Snake))
        {
            Die(DeathCause.GuardCollision);
        }
    }

    private void MoveDragonIfDue()
    {
        if (!_state.Dragon.IsPresent || _state.Apple is null)
        {
            return;
        }

        if (!DragonAI.ShouldMove(_state.Tick, _state.Definition.SpeedHz))
        {
            return;
        }

        var direction = DragonAI.ChooseStep(
            _state.Definition,
            _state.Layout,
            _state.Dragon.Segments,
            _state.Snake,
            _state.Apple);
        if (direction is null)
        {
            return;
        }

        var segments = DragonAI.Advance(_state.Dragon.Segments, direction.Value);
        _state.Dragon = new DragonState(segments, direction.Value);

        var newHead = segments[0];
        if (_state.Apple == newHead)
        {
            _state.Apple = null;
            _events.Add(new DragonStoleApple(newHead));
        }

        if (DragonAI.TouchesSnake(segments, _state.Snake))
        {
            Die(DeathCause.DragonCollision);
        }
    }

    /// <summary>Poskrbi, da je na mreži natanko eno jabolko, če je igra še v teku.&lt;/summary&gt;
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
        var head = _state.Snake[0];

        for (var y = 0; y < definition.Height; y++)
        {
            for (var x = 0; x < definition.Width; x++)
            {
                var position = new Position(x, y);
                if (!IsValidFoodPosition(position, definition, isFirstApple))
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

    private bool IsValidFoodPosition(Position position, LevelDefinition definition, bool isFirstApple)
    {
        if (!position.IsWithin(definition.Width, definition.Height))
        {
            return false;
        }

        var layout = _state.Layout;
        if (layout.Rocks.Contains(position)
            || layout.FoodBlocked.Contains(position)
            || layout.Vents.Contains(position)
            || _state.Snake.Contains(position)
            || position == _state.Apple
            || DragonOccupies(position)
            || Portals.IsPortalCell(layout, position)
            || IsGuardLoopCell(layout, position))
        {
            return false;
        }

        if (isFirstApple && LevelBuilder.IsInStartRegion(position, definition))
        {
            return false;
        }

        return true;
    }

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

    private static bool IsGuardLoopCell(LevelLayout layout, Position position)
    {
        if (layout.GuardLoops.IsDefaultOrEmpty)
        {
            return false;
        }

        foreach (var loop in layout.GuardLoops)
        {
            if (!loop.Cells.IsDefaultOrEmpty && loop.Cells.Contains(position))
            {
                return true;
            }
        }

        return false;
    }

    private void UpdateFogIfEnabled()
    {
        if (_state.Definition.Mechanics.Fog && _state.Snake.Count > 0)
        {
            _state.Fog.Update(_state.Snake[0], _state.Layout);
        }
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
            SeenStatic = _state.Fog.SeenStatic.ToImmutableHashSet(),
        };
    }
}
