using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Mechanics;
using Kaca.Core.Random;

namespace Kaca.Tests;

/// <summary>
/// Avtomatiziran dokaz premagljivosti: deterministični iskalni bot (BFS s časovnim načrtom)
/// odigra vsako stopnjo z več semeni. Bot pozna celotno postavitev in se izogiba celotnim
/// zankam stražarjev ter vsem ognjenim odprtinam; za vsak korak preveri varnost s kloniranim
/// <see cref="GameEngine"/>.
/// </summary>
public sealed class LevelBeatabilityTests
{
    private const int SeedCount = 2;
    private const int MaxAttemptsPerSeed = 12;

    [Fact]
    public void VseStopnje_SoPremagljive_ZDeterministicnimBotom()
    {
        foreach (var definition in LevelCatalog.All)
        {
            var layout = LevelBuilder.Build(definition);
            Assert.True(LevelValidator.Validate(definition, layout).IsSuccess);

            for (var seedIndex = 1; seedIndex <= SeedCount; seedIndex++)
            {
                var won = false;
                var attempts = 0;
                GameSnapshot? last = null;
                for (var attempt = 1; attempt <= MaxAttemptsPerSeed && !won; attempt++)
                {
                    attempts = attempt;
                    var bot = new SearchBot(definition, layout, seedIndex * 1000 + attempt);
                    last = bot.Play();
                    won = last.Phase == GamePhase.LevelCompleted;
                }

                Assert.True(
                    won,
                    $"{definition.Id} (seme {seedIndex * 1000}): bot ni zmagal v {MaxAttemptsPerSeed} poskusih; "
                    + $"zadnja faza {last?.Phase}, vzrok smrti {last?.DeathCause}, tick {last?.Tick}.");
            }
        }
    }
}

internal sealed class SearchBot
{
    private readonly LevelDefinition _definition;
    private readonly LevelLayout _layout;
    private readonly GameEngine _engine;
    private readonly int _maxTicks;
    private GameSnapshot _snapshot;

    public SearchBot(LevelDefinition definition, LevelLayout layout, int seed)
    {
        _definition = definition;
        _layout = layout;
        _engine = new GameEngine(definition, layout, new SeededRandomSource(seed));
        _snapshot = _engine.Snapshot;
        _maxTicks = Math.Max(4000, definition.ApplesToWin * definition.Width * definition.Height * 4);
    }

    public GameSnapshot Play()
    {
        var direction = Direction.Right;
        var plan = new Queue<Direction>();
        var planApple = _snapshot.Apple;
        var planTick = -100;
        var ticks = 0;

        while (_snapshot.Phase == GamePhase.Playing && ticks < _maxTicks)
        {
            var needReplan = plan.Count == 0 || _snapshot.Apple != planApple || ticks - planTick > 80;
            if (!needReplan && !IsSafeNow(_snapshot, direction, plan.Peek()))
            {
                needReplan = true;
            }

            if (needReplan)
            {
                var first = Plan(_snapshot, direction, out var newPlan);
                plan = first is not null ? newPlan : new Queue<Direction>();
                planApple = _snapshot.Apple;
                planTick = ticks;
                if (first is null)
                {
                    var safe = FallbackSafe(_snapshot, direction);
                    if (safe is { } step)
                    {
                        plan.Enqueue(step);
                    }
                }
            }

            Direction? turn = null;
            if (plan.Count > 0)
            {
                var next = plan.Dequeue();
                if (!IsSafeNow(_snapshot, direction, next))
                {
                    var safe = FallbackSafe(_snapshot, direction);
                    if (safe is { } step)
                    {
                        next = step;
                    }
                }

                turn = next == direction ? null : next;
            }

            var result = turn is { } t
                ? _engine.Step(GameInput.TurnTo(t))
                : _engine.Step(GameInput.None);
            if (turn is { } applied && applied != direction.Opposite())
            {
                direction = applied;
            }

            ticks++;
            _snapshot = result.Snapshot;
        }

        return _snapshot;
    }

    private static IEnumerable<Direction> Candidates(Direction current)
    {
        yield return current;
        foreach (var d in new[] { Direction.Up, Direction.Right, Direction.Down, Direction.Left })
        {
            if (d != current && d != current.Opposite())
            {
                yield return d;
            }
        }
    }

    private bool IsSafeNow(GameSnapshot s, Direction currentDirection, Direction turn)
    {
        var clone = new GameEngine(_definition, _layout, new SeededRandomSource(987654321));
        clone.Reset(new GameState
        {
            Definition = _definition,
            Layout = _layout,
            Tick = s.Tick,
            Phase = s.Phase,
            Snake = s.Snake.ToList(),
            Direction = currentDirection,
            Apple = s.Apple,
            FirstAppleSpawned = true,
            ApplesEaten = s.ApplesEaten,
            Score = s.Score,
            Guards = s.Guards.ToList(),
            Dragon = s.Dragon,
        });
        var step = turn == currentDirection ? GameInput.None : GameInput.TurnTo(turn);
        return clone.Step(step).Snapshot.Phase != GamePhase.GameOver;
    }

    private Direction? FallbackSafe(GameSnapshot s, Direction current)
    {
        foreach (var d in Candidates(current))
        {
            if (IsSafeNow(s, current, d))
            {
                return d;
            }
        }

        return null;
    }

    private Direction? Plan(GameSnapshot s, Direction current, out Queue<Direction> plan)
    {
        plan = new Queue<Direction>();
        if (s.Apple is not { } apple)
        {
            return null;
        }

        var blocked = new HashSet<Position>(s.Snake.Take(Math.Max(0, s.Snake.Length - 1)));
        foreach (var loop in _layout.GuardLoops)
        {
            blocked.UnionWith(loop.Cells);
        }

        blocked.UnionWith(_layout.Vents);
        if (s.Dragon.IsPresent)
        {
            blocked.UnionWith(s.Dragon.Segments);
        }

        var actions = Bfs(s, blocked, apple, current);
        if (actions is null)
        {
            return null;
        }

        plan = actions;
        return plan.Count > 0 ? plan.Peek() : null;
    }

    private Queue<Direction>? Bfs(GameSnapshot s, HashSet<Position> blocked, Position target, Direction startDir)
    {
        var dragonTimeline = s.Dragon.IsPresent ? PredictDragon(s, target) : null;
        var visited = new HashSet<(int, Direction, int)>();
        var queue = new Queue<SearchNode>();
        queue.Enqueue(new SearchNode(s.Head, startDir, 0, null, default));
        visited.Add((Pack(s.Head), startDir, s.Tick % 24));
        var nodes = 0;

        while (queue.Count > 0 && nodes++ < 60000)
        {
            var node = queue.Dequeue();
            var nextTick = s.Tick + node.Steps + 1;
            var slides = _definition.Mechanics.HasIce && _layout.IceTiles.Contains(node.Pos) ? 2 : 1;
            foreach (var d in new[] { Direction.Up, Direction.Right, Direction.Down, Direction.Left })
            {
                if (d == node.Dir.Opposite())
                {
                    continue;
                }

                var pos = node.Pos;
                var ok = true;
                for (var step = 0; step < slides; step++)
                {
                    var nxt = pos.Translate(d);
                    if (_definition.Edge == EdgeBehavior.Wrap)
                    {
                        nxt = CollisionRules.WrapIfNeeded(nxt, _definition);
                    }

                    if (CollisionRules.IsOutside(nxt, _definition) || _layout.Rocks.Contains(nxt))
                    {
                        ok = false;
                        break;
                    }

                    if (blocked.Contains(nxt) && nxt != s.Snake[^1])
                    {
                        ok = false;
                        break;
                    }

                    if (Portals.IsPortalCell(_layout, nxt))
                    {
                        var pair = Portals.FindPair(_layout, nxt)!;
                        nxt = pair.PartnerOf(nxt);
                        if (blocked.Contains(nxt) && nxt != s.Snake[^1])
                        {
                            ok = false;
                            break;
                        }
                    }

                    pos = nxt;
                    if (step == 0 && pos == target)
                    {
                        break;
                    }
                }

                if (!ok)
                {
                    continue;
                }

                if (pos == target)
                {
                    return Reconstruct(node, d);
                }

                if (dragonTimeline is not null
                    && dragonTimeline.TryGetValue(nextTick, out var dragon)
                    && dragon.Contains(pos))
                {
                    continue;
                }

                if (s.Snake.Contains(pos))
                {
                    continue;
                }

                if (!visited.Add((Pack(pos), d, nextTick % 24)))
                {
                    continue;
                }

                queue.Enqueue(new SearchNode(pos, d, node.Steps + 1, node, d));
            }
        }

        return null;
    }

    private static Queue<Direction> Reconstruct(SearchNode node, Direction last)
    {
        var path = new List<Direction> { last };
        var cur = node;
        while (cur.Parent is not null)
        {
            path.Add(cur.Action);
            cur = cur.Parent;
        }

        path.Reverse();
        return new Queue<Direction>(path);
    }

    private Dictionary<int, HashSet<Position>> PredictDragon(GameSnapshot s, Position apple)
    {
        var result = new Dictionary<int, HashSet<Position>>();
        var segments = s.Dragon.Segments;
        var limit = s.Tick + 100;
        for (var t = s.Tick + 1; t <= limit; t++)
        {
            if (DragonAI.ShouldMove(t, _definition.SpeedHz))
            {
                var dir = DragonAI.ChooseStep(_definition, _layout, segments.ToList(), s.Snake, apple);
                if (dir is not null)
                {
                    segments = DragonAI.Advance(segments, dir.Value);
                }
            }

            result[t] = segments.ToHashSet();
        }

        return result;
    }

    private int Pack(Position p) => p.Y * _definition.Width + p.X;

    private sealed class SearchNode
    {
        public SearchNode(Position pos, Direction dir, int steps, SearchNode? parent, Direction action)
        {
            Pos = pos;
            Dir = dir;
            Steps = steps;
            Parent = parent;
            Action = action;
        }

        public Position Pos { get; }

        public Direction Dir { get; }

        public int Steps { get; }

        public SearchNode? Parent { get; }

        public Direction Action { get; }
    }
}
