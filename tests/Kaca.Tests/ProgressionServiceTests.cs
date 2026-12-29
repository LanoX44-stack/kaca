using System.Collections.Immutable;
using Kaca.Core.Levels;
using Kaca.Core.Progression;
using Kaca.Core.Skins;
using Kaca.Tests.Fakes;

namespace Kaca.Tests;

public sealed class ProgressionServiceTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void NovProfil_ImaZacetnoStanje()
    {
        var time = new FakeTimeProvider(FixedNow);

        var profile = ProgressionService.CreateNew(time);

        Assert.Equal(1, profile.SchemaVersion);
        Assert.Empty(profile.CompletedLevels);
        Assert.Empty(profile.BestScores);
        Assert.Equal(new[] { 1 }, profile.UnlockedLevels.OrderBy(x => x).ToArray());
        Assert.Equal(new[] { "skin-zelena" }, profile.UnlockedSkins.OrderBy(x => x, StringComparer.Ordinal).ToArray());
        Assert.Equal("skin-zelena", profile.SelectedSkinId);
        Assert.Equal(FixedNow, profile.UpdatedAtUtc);
    }

    [Fact]
    public void PrvaDokoncanaStopnja1_OdkleniStopnjo2InBakreno()
    {
        var time = new FakeTimeProvider(FixedNow);
        var profile = ProgressionService.CreateNew(time);
        time.UtcNow = FixedNow.AddMinutes(5);

        var result = ProgressionService.ApplyLevelCompleted(profile, 1, 80, time);

        Assert.True(result.FirstCompletion);
        Assert.True(result.NewBestScore);
        Assert.Null(result.PreviousBestScore);
        Assert.Equal(new[] { 2 }, result.NewlyUnlockedLevels.ToArray());
        Assert.Equal(new[] { "skin-bakrena" }, result.NewlyUnlockedSkins.ToArray());
        Assert.Equal(2, result.Messages.Length);
        Assert.Contains(result.Messages, m => m.Contains("stopnja 2", StringComparison.Ordinal));
        Assert.Contains(result.Messages, m => m.Contains("Bakrena", StringComparison.Ordinal));
        Assert.True(result.HasUnlocks);

        var updated = result.Profile;
        Assert.Equal(new[] { 1 }, updated.CompletedLevels.ToArray());
        Assert.Equal(80, updated.BestScores[1]);
        Assert.Equal(new[] { 1, 2 }, updated.UnlockedLevels.OrderBy(x => x).ToArray());
        Assert.Equal(new[] { "skin-bakrena", "skin-zelena" }, updated.UnlockedSkins.OrderBy(x => x, StringComparer.Ordinal).ToArray());
        Assert.Equal("skin-zelena", updated.SelectedSkinId);
        Assert.Equal(FixedNow.AddMinutes(5), updated.UpdatedAtUtc);

        // Vhodni profil ostane nespremenjen.
        Assert.Empty(profile.CompletedLevels);
        Assert.Empty(profile.BestScores);
        Assert.Equal(new[] { 1 }, profile.UnlockedLevels.ToArray());
        Assert.Equal(new[] { "skin-zelena" }, profile.UnlockedSkins.ToArray());
    }

    [Fact]
    public void ZaporednoDokoncanjeStopenj1do9_OdklepaVse()
    {
        var time = new FakeTimeProvider(FixedNow);
        var profile = ProgressionService.CreateNew(time);

        for (var level = 1; level <= 9; level++)
        {
            var score = level * 100;
            var result = ProgressionService.ApplyLevelCompleted(profile, level, score, time);
            time.UtcNow = time.UtcNow.AddSeconds(1);
            profile = result.Profile;

            Assert.True(result.FirstCompletion, $"Stopnja {level} bi morala biti prvič dokončana.");
            Assert.True(result.NewBestScore);
            Assert.Equal(score, profile.BestScores[level]);
            Assert.Equal(level, result.Profile.CompletedLevels.Count);

            var expectedSkin = SkinCatalog.FindForLevel(level)!;
            Assert.Equal(new[] { expectedSkin.Id }, result.NewlyUnlockedSkins.ToArray());
            Assert.Equal(new[] { expectedSkin.Id }, profile.UnlockedSkins.Where(id => id == expectedSkin.Id).ToArray());

            if (level < 9)
            {
                Assert.Equal(new[] { level + 1 }, result.NewlyUnlockedLevels.ToArray());
                Assert.Contains(level + 1, profile.UnlockedLevels);
                Assert.Equal(level + 1, profile.UnlockedLevels.Count);
            }
            else
            {
                Assert.Empty(result.NewlyUnlockedLevels);
            }

            Assert.Equal(level + 1, profile.UnlockedSkins.Count);
        }

        Assert.Equal(9, profile.CompletedLevels.Count);
        Assert.Equal(Enumerable.Range(1, 9).ToArray(), profile.CompletedLevels.OrderBy(x => x).ToArray());
        Assert.Equal(Enumerable.Range(1, 9).ToArray(), profile.UnlockedLevels.OrderBy(x => x).ToArray());
        Assert.Equal(10, profile.UnlockedSkins.Count);
        Assert.All(SkinCatalog.All, skin => Assert.Contains(skin.Id, profile.UnlockedSkins));
        Assert.Equal(9, profile.BestScores.Count);
    }

    [Fact]
    public void PonovnoDokoncanje_NeOdklepaZnova_InSpremeniNajboljsegaSamoNavzgor()
    {
        var time = new FakeTimeProvider(FixedNow);
        var profile = ProgressionService.CreateNew(time);
        profile = ProgressionService.ApplyLevelCompleted(profile, 1, 100, time).Profile;
        var second = ProgressionService.ApplyLevelCompleted(profile, 2, 90, time);
        profile = second.Profile;
        Assert.True(second.FirstCompletion);
        Assert.Equal(90, profile.BestScores[2]);

        var worse = ProgressionService.ApplyLevelCompleted(profile, 2, 60, time);
        Assert.False(worse.FirstCompletion);
        Assert.False(worse.NewBestScore);
        Assert.Equal(90, worse.PreviousBestScore);
        Assert.Equal(90, worse.Profile.BestScores[2]);
        Assert.Empty(worse.NewlyUnlockedLevels);
        Assert.Empty(worse.NewlyUnlockedSkins);
        Assert.Empty(worse.Messages);
        Assert.False(worse.HasUnlocks);
        Assert.Equal(profile.UnlockedLevels.Count, worse.Profile.UnlockedLevels.Count);
        Assert.Equal(profile.UnlockedSkins.Count, worse.Profile.UnlockedSkins.Count);

        var better = ProgressionService.ApplyLevelCompleted(worse.Profile, 2, 120, time);
        Assert.False(better.FirstCompletion);
        Assert.True(better.NewBestScore);
        Assert.Equal(90, better.PreviousBestScore);
        Assert.Equal(120, better.Profile.BestScores[2]);
        Assert.Empty(better.NewlyUnlockedLevels);
        Assert.Empty(better.NewlyUnlockedSkins);
    }

    [Fact]
    public void IzbiraZaklenjenegaSkina_JeZavrnjena_ProfOstaneNespremenjen()
    {
        var time = new FakeTimeProvider(FixedNow);
        var profile = ProgressionService.CreateNew(time);
        var original = profile;

        var locked = ProgressionService.SelectSkin(profile, "skin-carska", time);

        Assert.False(locked.IsSuccess);
        Assert.Equal(SkinSelectError.LockedSkin, locked.Error);
        Assert.Same(original, locked.Profile);
        Assert.Equal("skin-zelena", profile.SelectedSkinId);

        var unknown = ProgressionService.SelectSkin(profile, "skin-neobstaja", time);
        Assert.False(unknown.IsSuccess);
        Assert.Equal(SkinSelectError.UnknownSkin, unknown.Error);
        Assert.Same(original, unknown.Profile);

        // Po odklenitvi ista izbira uspe.
        var unlockedProfile = profile;
        for (var level = 1; level <= 9; level++)
        {
            unlockedProfile = ProgressionService.ApplyLevelCompleted(unlockedProfile, level, 100 + level, time).Profile;
        }

        time.UtcNow = FixedNow.AddHours(1);
        var selected = ProgressionService.SelectSkin(unlockedProfile, "skin-carska", time);
        Assert.True(selected.IsSuccess);
        Assert.Equal(SkinSelectError.None, selected.Error);
        Assert.Equal("skin-carska", selected.Profile.SelectedSkinId);
        Assert.Equal(FixedNow.AddHours(1), selected.Profile.UpdatedAtUtc);
        Assert.Equal("skin-zelena", profile.SelectedSkinId);

        // Ista izbira je uspešna in ne spremeni profila.
        var again = ProgressionService.SelectSkin(selected.Profile, "skin-carska", time);
        Assert.True(again.IsSuccess);
        Assert.Equal("skin-carska", again.Profile.SelectedSkinId);
    }

    [Fact]
    public void IzbiranjeOdklenjenihSkinov_TakojUspe()
    {
        var time = new FakeTimeProvider(FixedNow);
        var profile = ProgressionService.CreateNew(time);
        profile = ProgressionService.ApplyLevelCompleted(profile, 1, 50, time).Profile;

        var selected = ProgressionService.SelectSkin(profile, "skin-bakrena", time);

        Assert.True(selected.IsSuccess);
        Assert.Equal("skin-bakrena", selected.Profile.SelectedSkinId);
        Assert.Equal("skin-bakrena", ProfileAssert.Selected(selected.Profile));
    }

    [Fact]
    public void Reset_VrneZacetniProfil()
    {
        var time = new FakeTimeProvider(FixedNow);
        var profile = ProgressionService.CreateNew(time);
        profile = ProgressionService.ApplyLevelCompleted(profile, 1, 80, time).Profile;
        profile = ProgressionService.SelectSkin(profile, "skin-bakrena", time).Profile;
        time.UtcNow = FixedNow.AddDays(1);

        var reset = ProgressionService.Reset(profile, time);

        Assert.Equal(ProgressionService.CreateNew(time), reset);
        Assert.Empty(reset.CompletedLevels);
        Assert.Empty(reset.BestScores);
        Assert.Equal(new[] { 1 }, reset.UnlockedLevels.ToArray());
        Assert.Equal(new[] { "skin-zelena" }, reset.UnlockedSkins.ToArray());
        Assert.Equal("skin-zelena", reset.SelectedSkinId);
        Assert.Equal(1, reset.SchemaVersion);
        Assert.Equal(FixedNow.AddDays(1), reset.UpdatedAtUtc);
        Assert.NotEmpty(profile.CompletedLevels);
        Assert.Equal("skin-bakrena", profile.SelectedSkinId);
    }

    [Fact]
    public void PravilaOdklepanja()
    {
        Assert.Equal(2, UnlockRules.NextUnlockedLevel(1));
        Assert.Equal(9, UnlockRules.NextUnlockedLevel(8));
        Assert.Null(UnlockRules.NextUnlockedLevel(9));
        Assert.Null(UnlockRules.NextUnlockedLevel(0));
        Assert.Null(UnlockRules.NextUnlockedLevel(10));

        Assert.Null(UnlockRules.SkinForLevel(0));
        Assert.Equal("skin-bakrena", UnlockRules.SkinForLevel(1)!.Id);
        Assert.Equal("skin-carska", UnlockRules.SkinForLevel(9)!.Id);
        Assert.Null(UnlockRules.SkinForLevel(10));

        var profile = ProgressionService.CreateNew(new FakeTimeProvider(FixedNow));
        Assert.True(UnlockRules.IsLevelUnlocked(profile, 1));
        Assert.False(UnlockRules.IsLevelUnlocked(profile, 2));
        Assert.True(UnlockRules.IsSkinUnlocked(profile, "skin-zelena"));
        Assert.False(UnlockRules.IsSkinUnlocked(profile, "skin-bakrena"));
        Assert.False(UnlockRules.IsSkinUnlocked(profile, ""));
        Assert.False(UnlockRules.IsSkinUnlocked(profile, "neobstaja"));
    }

    [Fact]
    public void NeveljavniArgumenti_VrzejoIzjemo()
    {
        var profile = ProgressionService.CreateNew(new FakeTimeProvider(FixedNow));

        Assert.Throws<ArgumentOutOfRangeException>(() => ProgressionService.ApplyLevelCompleted(profile, 0, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProgressionService.ApplyLevelCompleted(profile, 10, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => ProgressionService.ApplyLevelCompleted(profile, 1, -1));
        Assert.Throws<ArgumentNullException>(() => ProgressionService.ApplyLevelCompleted(null!, 1, 1));
        Assert.Throws<ArgumentNullException>(() => ProgressionService.SelectSkin(null!, "skin-zelena"));
        Assert.Throws<ArgumentNullException>(() => ProgressionService.Reset(null!));
    }

    private static class ProfileAssert
    {
        public static string Selected(PlayerProfile profile) => profile.SelectedSkinId;
    }
}
