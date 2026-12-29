using Kaca.Core.Levels;
using Kaca.Core.Skins;

namespace Kaca.Core.Progression;

/// <summary>Čista pravila odklepanja stopenj in skinov. UnlockLevel skina je edini vir resnice za povezavo skin–stopnja.&lt;/summary&gt;
public static class UnlockRules
{
    /// <summary>Naslednja stopnja, ki se odklene z dokončanjem podane stopnje, ali null po zadnji stopnji.&lt;/summary&gt;
    public static int? NextUnlockedLevel(int completedLevel)
    {
        return completedLevel >= PlayerProfile.FirstLevel && completedLevel < LevelCatalog.Count
            ? completedLevel + 1
            : null;
    }

    /// <summary>Skin, ki se odklene z dokončanjem podane stopnje, ali null, če ga ni.&lt;/summary&gt;
    public static SkinDefinition? SkinForLevel(int level) => SkinCatalog.FindForLevel(level);

    public static bool IsLevelUnlocked(PlayerProfile profile, int level)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return profile.UnlockedLevels.Contains(level);
    }

    public static bool IsSkinUnlocked(PlayerProfile profile, string skinId)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return !string.IsNullOrEmpty(skinId) && profile.UnlockedSkins.Contains(skinId);
    }
}
