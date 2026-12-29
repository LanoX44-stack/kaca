using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Kaca.Core.Progression;

/// <summary>Nespremenljiv napredek igralca.</summary>
public sealed record PlayerProfile
{
    public const int CurrentSchemaVersion = 1;
    public const int FirstLevel = 1;
    public const string StartingSkinId = "skin-zelena";

    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    [JsonPropertyName("completedLevels")]
    public ImmutableHashSet<int> CompletedLevels { get; init; } = ImmutableHashSet<int>.Empty;

    [JsonPropertyName("bestScores")]
    public ImmutableDictionary<int, int> BestScores { get; init; } = ImmutableDictionary<int, int>.Empty;

    [JsonPropertyName("unlockedLevels")]
    public ImmutableHashSet<int> UnlockedLevels { get; init; } = ImmutableHashSet.Create(FirstLevel);

    [JsonPropertyName("unlockedSkins")]
    public ImmutableHashSet<string> UnlockedSkins { get; init; } = ImmutableHashSet.Create(StartingSkinId);

    [JsonPropertyName("selectedSkin")]
    public string SelectedSkinId { get; init; } = StartingSkinId;

    [JsonPropertyName("updatedAtUtc")]
    public DateTimeOffset UpdatedAtUtc { get; init; } = default;

    public static PlayerProfile CreateNew(DateTimeOffset updatedAtUtc = default) => new() { UpdatedAtUtc = updatedAtUtc };

    public bool Equals(PlayerProfile? other)
    {
        return other is not null
            && SchemaVersion == other.SchemaVersion
            && CompletedLevels.SetEquals(other.CompletedLevels)
            && BestScores.Count == other.BestScores.Count
            && BestScores.All(pair => other.BestScores.TryGetValue(pair.Key, out var score) && score == pair.Value)
            && UnlockedLevels.SetEquals(other.UnlockedLevels)
            && UnlockedSkins.SetEquals(other.UnlockedSkins)
            && string.Equals(SelectedSkinId, other.SelectedSkinId, StringComparison.Ordinal)
            && UpdatedAtUtc == other.UpdatedAtUtc;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(
            SchemaVersion,
            CompletedLevels.Count,
            BestScores.Count,
            UnlockedLevels.Count,
            UnlockedSkins.Count,
            SelectedSkinId,
            UpdatedAtUtc);
    }
}
