namespace Kaca.Core.Levels;

/// <summary>Obnašanje ob robu mreže.</summary>
public enum EdgeBehavior
{
    Wrap = 0,
    Solid = 1,
}

/// <summary>Mehanike in število posebnih objektov v stopnji.</summary>
public sealed record MechanicSet(
    int RockCount = 0,
    int PortalPairs = 0,
    bool Fog = false,
    int IceBlockCount = 0,
    int FireVentCount = 0,
    int GuardLoopCount = 0,
    bool Dragon = false)
{
    public static MechanicSet None { get; } = new();

    public int IceTileCount => IceBlockCount * 4;

    public bool HasPortals => PortalPairs > 0;

    public bool HasIce => IceBlockCount > 0;

    public bool HasFireVents => FireVentCount > 0;

    public bool HasGuards => GuardLoopCount > 0;
}

/// <summary>Normativni opis posamezne stopnje.</summary>
public sealed record LevelDefinition(
    int Number,
    string Id,
    string Name,
    int Width,
    int Height,
    int SpeedHz,
    int ApplesToWin,
    EdgeBehavior Edge,
    MechanicSet Mechanics,
    int LayoutSeed);
