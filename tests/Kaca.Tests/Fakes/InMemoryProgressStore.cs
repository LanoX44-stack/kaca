using Kaca.Core.Common;
using Kaca.Core.Progression;

namespace Kaca.Tests.Fakes;

internal sealed class InMemoryProgressStore : IProgressStore
{
    public InMemoryProgressStore(PlayerProfile? initial = null)
    {
        Profile = initial ?? PlayerProfile.CreateNew();
        IsNewOnLoad = initial is null;
    }

    public PlayerProfile Profile { get; set; }

    public bool IsNewOnLoad { get; set; }

    public bool CorruptionRecoveredOnLoad { get; set; }

    public string? CorruptBackupPathOnLoad { get; set; }

    public bool FailSaves { get; set; }

    public Exception? SaveException { get; set; }

    public int LoadCount { get; private set; }

    public int SaveCount { get; private set; }

    public Task<Result<ProfileLoadResult>> LoadAsync(CancellationToken cancellationToken = default)
    {
        LoadCount++;
        return Task.FromResult(Result<ProfileLoadResult>.Ok(new ProfileLoadResult(
            Profile,
            IsNewOnLoad,
            CorruptionRecoveredOnLoad,
            CorruptBackupPathOnLoad)));
    }

    public Task<Result> SaveAsync(PlayerProfile profile, CancellationToken cancellationToken = default)
    {
        if (SaveException is not null)
        {
            throw SaveException;
        }

        if (FailSaves)
        {
            return Task.FromResult(Result.Fail("Shranjevanje ni uspelo (test)."));
        }

        SaveCount++;
        Profile = profile;
        IsNewOnLoad = false;
        CorruptionRecoveredOnLoad = false;
        CorruptBackupPathOnLoad = null;
        return Task.FromResult(Result.Ok());
    }
}
