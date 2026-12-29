using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Mechanics;
using Kaca.Core.Skins;

namespace Kaca.Cli.Rendering;

/// <summary>Podatki stranske plošče igralnega zaslona.</summary>
public sealed record HudModel
{
    public required int LevelNumber { get; init; }

    public int TotalLevels { get; init; } = LevelCatalog.Count;

    public required string LevelName { get; init; }

    public required int ApplesEaten { get; init; }

    public required int ApplesToWin { get; init; }

    public required int Score { get; init; }

    public int? BestScore { get; init; }

    public required string SkinName { get; init; }

    public bool Paused { get; init; }

    public GamePhase Phase { get; init; } = GamePhase.Playing;

    public DeathCause DeathCause { get; init; } = DeathCause.None;

    public int Tick { get; init; }

    public Position Head { get; init; }

    public bool IsGameOver => Phase == GamePhase.GameOver;

    public bool FogEnabled { get; init; }

    public string? VentStatus { get; init; }

    public string? DragonStatus { get; init; }

    public string? Notice { get; init; }

    public static string DescribeDeathCause(DeathCause cause)
    {
        return cause switch
        {
            DeathCause.Wall => "trk v rob",
            DeathCause.Self => "ugriz v lastno telo",
            DeathCause.Rock => "trk v skalo",
            DeathCause.PortalBlocked => "blokiran portal",
            DeathCause.FireVent => "ognjena odprtina",
            DeathCause.GuardCollision => "trk s stražarjem",
            DeathCause.DragonCollision => "trk z Zmajem",
            _ => "neznan vzrok",
        };
    }

    public static HudModel FromSnapshot(
        GameSnapshot snapshot,
        SkinDefinition skin,
        int? bestScore = null,
        bool paused = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(skin);

        string? ventStatus = null;
        if (!snapshot.Layout.Vents.IsEmpty)
        {
            var phase = FireVents.Phase(snapshot.Tick);
            var ticks = FireVents.TicksUntilEruption(snapshot.Tick);
            ventStatus = phase switch
            {
                FireVentPhase.Calm => $"mirno ({ticks})",
                FireVentPhase.Warning => $"opozorilo ({ticks})",
                FireVentPhase.Eruption => "izbruh!",
                _ => $"ohlajanje ({ticks})",
            };
        }

        string? dragonStatus = null;
        if (snapshot.Dragon.IsPresent)
        {
            dragonStatus = snapshot.Dragon.Head == snapshot.Head
                ? "ob kači"
                : "aktiven";
        }

        return new HudModel
        {
            LevelNumber = snapshot.LevelNumber,
            LevelName = snapshot.LevelName,
            ApplesEaten = snapshot.ApplesEaten,
            ApplesToWin = snapshot.ApplesToWin,
            Score = snapshot.Score,
            BestScore = bestScore,
            SkinName = skin.Name,
            Paused = paused,
            Phase = snapshot.Phase,
            DeathCause = snapshot.DeathCause,
            Tick = snapshot.Tick,
            Head = snapshot.Head,
            FogEnabled = snapshot.Definition.Mechanics.Fog,
            VentStatus = ventStatus,
            DragonStatus = dragonStatus,
        };
    }
}
