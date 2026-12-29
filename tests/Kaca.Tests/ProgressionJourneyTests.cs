using System.Collections.Immutable;
using Kaca.Core.Progression;
using Kaca.Core.Skins;
using Kaca.Tests.Fakes;

namespace Kaca.Tests;

public sealed class ProgressionJourneyTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task PotovanjeOdNovegaProfilaDoVsehSkinov_OhraniStanjePoPonovnemZagonu()
    {
        var time = new FakeTimeProvider(FixedNow);
        var store = new InMemoryProgressStore(initial: null);

        var loaded = await store.LoadAsync();
        Assert.True(loaded.IsSuccess);
        Assert.True(loaded.Value.IsNew);
        var profile = loaded.Value.Profile;
        Assert.Empty(profile.CompletedLevels);
        Assert.Equal(ImmutableHashSet.Create(1), profile.UnlockedLevels);
        Assert.Equal(ImmutableHashSet.Create("skin-zelena"), profile.UnlockedSkins);
        Assert.Equal("skin-zelena", profile.SelectedSkinId);

        for (var level = 1; level <= 9; level++)
        {
            time.UtcNow = FixedNow.AddMinutes(level);
            var score = 1000 + level * 137;
            var result = ProgressionService.ApplyLevelCompleted(profile, level, score, time);

            Assert.True(result.FirstCompletion, $"Stopnja {level} bi morala biti prvič dokončana.");
            Assert.True(result.NewBestScore);
            Assert.Equal(level, result.Profile.CompletedLevels.Count);
            Assert.Contains(level, result.Profile.CompletedLevels);
            Assert.Equal(score, result.Profile.BestScores[level]);

            var expectedLevels = Enumerable.Range(1, Math.Min(level + 1, 9)).ToImmutableHashSet();
            Assert.Equal(expectedLevels, result.Profile.UnlockedLevels);

            var expectedSkin = SkinCatalog.FindForLevel(level)!;
            Assert.Equal(expectedSkin.Id, Assert.Single(result.NewlyUnlockedSkins));
            Assert.Equal(level + 1, result.Profile.UnlockedSkins.Count);
            Assert.Contains(expectedSkin.Id, result.Profile.UnlockedSkins);

            if (level < 9)
            {
                Assert.Equal(level + 1, Assert.Single(result.NewlyUnlockedLevels));
            }
            else
            {
                Assert.Empty(result.NewlyUnlockedLevels);
            }

            var save = await store.SaveAsync(result.Profile);
            Assert.True(save.IsSuccess);
            Assert.Equal(result.Profile, store.Profile);
            profile = result.Profile;
        }

        Assert.Equal(9, profile.CompletedLevels.Count);
        Assert.Equal(Enumerable.Range(1, 9), profile.CompletedLevels.OrderBy(number => number));
        Assert.Equal(Enumerable.Range(1, 9), profile.UnlockedLevels.OrderBy(number => number));
        Assert.Equal(10, profile.UnlockedSkins.Count);
        Assert.All(SkinCatalog.All, skin => Assert.Contains(skin.Id, profile.UnlockedSkins));
        Assert.Equal(9, profile.BestScores.Count);

        // Izbira skina Carska takoj uspe in se shrani.
        var select = ProgressionService.SelectSkin(profile, "skin-carska", time);
        Assert.True(select.IsSuccess);
        Assert.Equal("skin-carska", select.Profile.SelectedSkinId);
        Assert.True((await store.SaveAsync(select.Profile)).IsSuccess);

        // Ponovni zagon: nov store naloži isto stanje.
        var restartedStore = new InMemoryProgressStore(store.Profile);
        var restarted = await restartedStore.LoadAsync();
        Assert.True(restarted.IsSuccess);
        Assert.Equal(select.Profile, restarted.Value.Profile);
        Assert.Equal("skin-carska", restarted.Value.Profile.SelectedSkinId);
        Assert.Equal(10, restarted.Value.Profile.UnlockedSkins.Count);
        Assert.Equal(10, store.SaveCount);
    }
}
