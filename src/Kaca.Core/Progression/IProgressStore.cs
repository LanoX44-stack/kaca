using Kaca.Core.Common;

namespace Kaca.Core.Progression;

/// <summary>Rezultat nalaganja profila.</summary>
public sealed record ProfileLoadResult(
    PlayerProfile Profile,
    bool IsNew = false,
    bool CorruptionRecovered = false,
    string? CorruptBackupPath = null);

/// <summary>Trajna shramba napredka.</summary>
public interface IProgressStore
{
    Task<Result<ProfileLoadResult>> LoadAsync(CancellationToken cancellationToken = default);

    Task<Result> SaveAsync(PlayerProfile profile, CancellationToken cancellationToken = default);
}
