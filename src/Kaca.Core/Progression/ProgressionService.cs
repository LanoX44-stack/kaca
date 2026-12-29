using System.Collections.Immutable;
using Kaca.Core.Levels;
using Kaca.Core.Skins;

namespace Kaca.Core.Progression;

/// <summary>Rezultat zaključka stopnje: nov profil in opis sprememb.&lt;/summary&gt;
public sealed record ProgressionResult(
    PlayerProfile Profile,
    bool FirstCompletion,
    bool NewBestScore,
    int? PreviousBestScore,
    ImmutableArray<int> NewlyUnlockedLevels,
    ImmutableArray<string> NewlyUnlockedSkins,
    ImmutableArray<string> Messages)
{
    public bool HasUnlocks => !NewlyUnlockedLevels.IsDefaultOrEmpty || !NewlyUnlockedSkins.IsDefaultOrEmpty;
}

/// <summary>Napaka izbire skina.&lt;/summary&gt;
public enum SkinSelectError
{
    None = 0,
    UnknownSkin = 1,
    LockedSkin = 2,
}

/// <summary>Rezultat izbire skina; ob napaki ostane profil nespremenjen.&lt;/summary&gt;
public sealed record SkinSelectResult(PlayerProfile Profile, SkinSelectError Error, string Message)
{
    public bool IsSuccess => Error == SkinSelectError.None;
}

/// <summary>
/// Edino mesto, ki spreminja CompletedLevels, UnlockedLevels, UnlockedSkins, BestScores in SelectedSkinId.
/// Vse metode vrnejo nov, nespremenljiv profil; vhodnega profila ne spreminjajo.
/// &lt;/summary&gt;
public static class ProgressionService
{
    public static PlayerProfile CreateNew(TimeProvider? timeProvider = null)
    {
        var now = (timeProvider ?? TimeProvider.System).GetUtcNow();
        return PlayerProfile.CreateNew(now);
    }

    public static ProgressionResult ApplyLevelCompleted(
        PlayerProfile profile,
        int levelNumber,
        int score,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (levelNumber < PlayerProfile.FirstLevel || levelNumber > LevelCatalog.Count)
        {
            throw new ArgumentOutOfRangeException(
                nameof(levelNumber),
                levelNumber,
                $"Stopnja mora biti med {PlayerProfile.FirstLevel} in {LevelCatalog.Count}.");
        }

        if (score < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(score), score, "Rezultat ne sme biti negativen.");
        }

        var firstCompletion = !profile.CompletedLevels.Contains(levelNumber);
        int? previousBest = profile.BestScores.TryGetValue(levelNumber, out var existingBest) ? existingBest : null;
        var newBestScore = previousBest is null || score > previousBest.Value;

        var completedLevels = profile.CompletedLevels.Add(levelNumber);
        var bestScores = newBestScore ? profile.BestScores.SetItem(levelNumber, score) : profile.BestScores;
        var unlockedLevels = profile.UnlockedLevels.Add(levelNumber);
        var unlockedSkins = profile.UnlockedSkins;

        var newlyUnlockedLevels = ImmutableArray.CreateBuilder<int>();
        var newlyUnlockedSkins = ImmutableArray.CreateBuilder<string>();
        var messages = ImmutableArray.CreateBuilder<string>();

        if (firstCompletion)
        {
            var nextLevel = UnlockRules.NextUnlockedLevel(levelNumber);
            if (nextLevel is { } unlockedLevel && !unlockedLevels.Contains(unlockedLevel))
            {
                unlockedLevels = unlockedLevels.Add(unlockedLevel);
                newlyUnlockedLevels.Add(unlockedLevel);
                messages.Add($"Odklenjena stopnja {unlockedLevel}: {LevelCatalog.Get(unlockedLevel).Name}");
            }

            var skin = UnlockRules.SkinForLevel(levelNumber);
            if (skin is not null && !unlockedSkins.Contains(skin.Id))
            {
                unlockedSkins = unlockedSkins.Add(skin.Id);
                newlyUnlockedSkins.Add(skin.Id);
                messages.Add($"Odklenjen skin: {skin.Name}");
            }
        }

        var updatedAt = (timeProvider ?? TimeProvider.System).GetUtcNow();
        var updated = profile with
        {
            CompletedLevels = completedLevels,
            BestScores = bestScores,
            UnlockedLevels = unlockedLevels,
            UnlockedSkins = unlockedSkins,
            UpdatedAtUtc = updatedAt,
        };

        return new ProgressionResult(
            updated,
            firstCompletion,
            newBestScore,
            previousBest,
            newlyUnlockedLevels.ToImmutable(),
            newlyUnlockedSkins.ToImmutable(),
            messages.ToImmutable());
    }

    public static SkinSelectResult SelectSkin(
        PlayerProfile profile,
        string skinId,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var skin = SkinCatalog.FindById(skinId);
        if (skin is null)
        {
            return new SkinSelectResult(profile, SkinSelectError.UnknownSkin, $"Skin '{skinId}' ne obstaja.");
        }

        if (!profile.UnlockedSkins.Contains(skin.Id))
        {
            return new SkinSelectResult(profile, SkinSelectError.LockedSkin, $"Skin {skin.Name} še ni odklenjen.");
        }

        if (string.Equals(profile.SelectedSkinId, skin.Id, StringComparison.Ordinal))
        {
            return new SkinSelectResult(profile, SkinSelectError.None, $"Skin {skin.Name} je že izbran.");
        }

        var updated = profile with
        {
            SelectedSkinId = skin.Id,
            UpdatedAtUtc = (timeProvider ?? TimeProvider.System).GetUtcNow(),
        };
        return new SkinSelectResult(updated, SkinSelectError.None, $"Izbran skin: {skin.Name}");
    }

    public static PlayerProfile Reset(PlayerProfile profile, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return CreateNew(timeProvider);
    }
}
