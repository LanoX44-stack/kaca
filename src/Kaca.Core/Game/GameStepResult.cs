using System.Collections.Immutable;

namespace Kaca.Core.Game;

/// <summary>Rezultat enega koraka igre: posnetek in dogodki, izdani v tem koraku.</summary>
public sealed record GameStepResult(GameSnapshot Snapshot, ImmutableArray<GameEvent> Events)
{
    public GamePhase Phase => Snapshot.Phase;

    public static GameStepResult NoOp(GameSnapshot snapshot) => new(snapshot, []);
}
