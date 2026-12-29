using System.Collections.Immutable;
using Kaca.Core.Game;

namespace Kaca.Core.Rendering;

/// <summary>Iskra na polju, ki ga je zapustil rep; velja do (ne vključno) podanega ticka.</summary>
public sealed record TrailSparkle(Position Position, int ExpiresAtTick);

/// <summary>
/// Beleži polja, ki jih je zapustil rep kače. Iskra traja natanko dva ticka:
/// pojavi se na ticku premika in izgine pri ticku premik + 2.
/// </summary>
public sealed class TrailTracker
{
    private readonly List<TrailSparkle> _sparkles = [];
    private ImmutableArray<Position> _lastSnake = [];
    private int _lastTick = -1;
    private string? _lastLevelId;
    private bool _hasPrevious;

    public IReadOnlyList<TrailSparkle> Sparkles => _sparkles;

    public void Reset()
    {
        _sparkles.Clear();
        _lastSnake = [];
        _lastTick = -1;
        _lastLevelId = null;
        _hasPrevious = false;
    }

    public ImmutableArray<TrailSparkle> Observe(GameSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var tick = snapshot.Tick;
        var levelId = snapshot.Definition.Id;

        if (!_hasPrevious
            || !string.Equals(_lastLevelId, levelId, StringComparison.Ordinal)
            || tick < _lastTick)
        {
            _sparkles.Clear();
            Store(snapshot);
            return [];
        }

        _sparkles.RemoveAll(s => s.ExpiresAtTick <= tick);

        if (tick == _lastTick)
        {
            return _sparkles.ToImmutableArray();
        }

        if (!_lastSnake.IsDefaultOrEmpty && !snapshot.Snake.IsDefaultOrEmpty)
        {
            var oldTail = _lastSnake[^1];
            var newTail = snapshot.Snake[^1];
            if (oldTail != newTail)
            {
                _sparkles.RemoveAll(s => s.Position == oldTail);
                _sparkles.Add(new TrailSparkle(oldTail, tick + 2));
            }
        }

        Store(snapshot);
        return _sparkles.ToImmutableArray();
    }

    private void Store(GameSnapshot snapshot)
    {
        _lastTick = snapshot.Tick;
        _lastLevelId = snapshot.Definition.Id;
        _lastSnake = snapshot.Snake;
        _hasPrevious = true;
    }
}
