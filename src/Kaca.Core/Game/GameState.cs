using Kaca.Core.Levels;

namespace Kaca.Core.Game;

/// <summary>Notranje, med koraki spremenljivo stanje enega poskusa.</summary>
public sealed class GameState
{
    public required LevelDefinition Definition { get; init; }

    public required LevelLayout Layout { get; init; }

    public int Tick { get; set; }

    public GamePhase Phase { get; set; } = GamePhase.Playing;

    /// <summary>Segmenti kače od glave (indeks 0) do repa.</summary>
    public List<Position> Snake { get; set; } = [];

    public Direction Direction { get; set; } = Direction.Right;

    public Queue<Direction> PendingTurns { get; } = new();

    public Position? Apple { get; set; }

    public bool FirstAppleSpawned { get; set; }

    public int ApplesEaten { get; set; }

    public int Score { get; set; }

    public DeathCause DeathCause { get; set; } = DeathCause.None;

    public List<GuardState> Guards { get; set; } = [];

    public DragonState Dragon { get; set; } = DragonState.Empty;

    public HashSet<Position> SeenStatic { get; } = [];
}
