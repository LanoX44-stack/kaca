namespace Kaca.Core.Game;

/// <summary>Faza enega poskusa stopnje.</summary>
public enum GamePhase
{
    Playing = 0,
    LevelCompleted = 1,
    GameOver = 2,
}

/// <summary>Razlog za konec poskusa.</summary>
public enum DeathCause
{
    None = 0,
    Wall = 1,
    Self = 2,
    Rock = 3,
    PortalBlocked = 4,
    FireVent = 5,
    GuardCollision = 6,
    DragonCollision = 7,
}
