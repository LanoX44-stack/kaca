namespace Kaca.Core.Game;

/// <summary>Dogodek, ki ga jedro izda med korakom.</summary>
public abstract record GameEvent;

public sealed record AppleEaten(Position Position, int ApplesEaten, int Score) : GameEvent;

public sealed record LevelCompleted(int LevelNumber, int Score, int Bonus) : GameEvent;

public sealed record SnakeDied(DeathCause Cause, Position Head) : GameEvent;

public sealed record FoodSpawned(Position Position) : GameEvent;

public sealed record HazardWarning(int TicksUntilEruption) : GameEvent;

public sealed record DragonStoleApple(Position Position) : GameEvent;
