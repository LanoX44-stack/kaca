using System.Collections.Immutable;
using System.Text;
using System.Text.Json;
using Kaca.Core.Progression;
using Kaca.Core.Storage;
using Kaca.Tests.Fakes;

namespace Kaca.Tests;

public sealed class JsonProgressStoreTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 29, 12, 34, 56, 789, TimeSpan.Zero);

    [Fact]
    public async Task ManjkajocaDatoteka_UstvariNovProfilInGaShrani()
    {
        using var temp = new TempDirectory();
        var time = new FakeTimeProvider(FixedNow);
        var store = new JsonProgressStore(temp.Path, time);

        var result = await store.LoadAsync();

        Assert.True(result.IsSuccess, result.Error);
        Assert.True(result.Value.IsNew);
        Assert.False(result.Value.CorruptionRecovered);
        Assert.Null(result.Value.CorruptBackupPath);
        var profile = result.Value.Profile;
        Assert.Equal(1, profile.SchemaVersion);
        Assert.Empty(profile.CompletedLevels);
        Assert.Empty(profile.BestScores);
        Assert.Equal(new[] { 1 }, profile.UnlockedLevels.ToArray());
        Assert.Equal(new[] { "skin-zelena" }, profile.UnlockedSkins.ToArray());
        Assert.Equal("skin-zelena", profile.SelectedSkinId);
        Assert.Equal(FixedNow, profile.UpdatedAtUtc);
        Assert.True(File.Exists(store.ProfilePath));
        Assert.False(File.Exists(store.TempProfilePath));

        var json = await File.ReadAllTextAsync(store.ProfilePath);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.Equal(0, root.GetProperty("completedLevels").GetArrayLength());
        Assert.Empty(root.GetProperty("bestScores").EnumerateObject());
        Assert.Equal(1, root.GetProperty("unlockedLevels")[0].GetInt32());
        Assert.Equal("skin-zelena", root.GetProperty("unlockedSkins")[0].GetString());
        Assert.Equal("skin-zelena", root.GetProperty("selectedSkin").GetString());
        Assert.True(root.TryGetProperty("updatedAtUtc", out _));

        var secondStore = new JsonProgressStore(temp.Path, time);
        var second = await secondStore.LoadAsync();
        Assert.True(second.IsSuccess);
        Assert.False(second.Value.IsNew);
        Assert.False(second.Value.CorruptionRecovered);
        Assert.Equal(profile, second.Value.Profile);
    }

    [Fact]
    public async Task ShraniInNalozi_OhraniGlobokoEnakost()
    {
        using var temp = new TempDirectory();
        var time = new FakeTimeProvider(FixedNow);
        var store = new JsonProgressStore(temp.Path, time);
        var timestamp = new DateTimeOffset(2026, 12, 29, 10, 11, 12, 345, TimeSpan.Zero);
        var profile = new PlayerProfile
        {
            CompletedLevels = [1, 2, 5],
            BestScores = new Dictionary<int, int> { [1] = 80, [2] = 120, [5] = 300 }.ToImmutableDictionary(),
            UnlockedLevels = [1, 2, 3, 6],
            UnlockedSkins = ["skin-zelena", "skin-bakrena", "skin-srebrna"],
            SelectedSkinId = "skin-srebrna",
            UpdatedAtUtc = timestamp,
        };

        var save = await store.SaveAsync(profile);
        Assert.True(save.IsSuccess, save.Error);

        var loaded = await store.LoadAsync();

        Assert.True(loaded.IsSuccess, loaded.Error);
        Assert.Equal(profile, loaded.Value.Profile);
        Assert.Equal(timestamp, loaded.Value.Profile.UpdatedAtUtc);
        Assert.Equal("skin-srebrna", loaded.Value.Profile.SelectedSkinId);
        Assert.Equal(new[] { 1, 2, 5 }, loaded.Value.Profile.CompletedLevels.OrderBy(x => x).ToArray());
        Assert.Equal(120, loaded.Value.Profile.BestScores[2]);
        Assert.False(loaded.Value.IsNew);
    }

    [Fact]
    public async Task Shranjevanje_JeAtomskoPrekZacasneDatoteke()
    {
        using var temp = new TempDirectory();
        var time = new FakeTimeProvider(FixedNow);
        var store = new JsonProgressStore(temp.Path, time);
        var first = ProgressionService.CreateNew(time);
        Assert.True((await store.SaveAsync(first)).IsSuccess);
        var oldContent = await File.ReadAllTextAsync(store.ProfilePath);

        var second = first with
        {
            CompletedLevels = [1],
            UnlockedLevels = [1, 2],
            UnlockedSkins = ["skin-zelena", "skin-bakrena"],
            SelectedSkinId = "skin-bakrena",
            UpdatedAtUtc = FixedNow.AddMinutes(1),
        };

        var hookCalled = false;
        store.MoveTempFileForTests = async (tempPath, targetPath, ct) =>
        {
            hookCalled = true;
            Assert.True(File.Exists(tempPath));
            Assert.Equal(targetPath, store.ProfilePath);
            Assert.Equal(store.TempProfilePath, tempPath);
            // V trenutku pred premikom je ciljna datoteka še vedno stara.
            Assert.Equal(oldContent, await File.ReadAllTextAsync(targetPath, ct));
            var newContent = await File.ReadAllTextAsync(tempPath, ct);
            Assert.Contains("skin-bakrena", newContent, StringComparison.Ordinal);
            File.Move(tempPath, targetPath, overwrite: true);
        };

        var save = await store.SaveAsync(second);

        Assert.True(save.IsSuccess, save.Error);
        Assert.True(hookCalled);
        Assert.False(File.Exists(store.TempProfilePath));
        var loaded = await store.LoadAsync();
        Assert.Equal(second, loaded.Value.Profile);
    }

    [Fact]
    public async Task ShranjevanjeObNapaki_CiljnaDatotekaOstaneNespremenjena()
    {
        using var temp = new TempDirectory();
        var time = new FakeTimeProvider(FixedNow);
        var store = new JsonProgressStore(temp.Path, time);
        var first = ProgressionService.CreateNew(time);
        Assert.True((await store.SaveAsync(first)).IsSuccess);
        var oldContent = await File.ReadAllTextAsync(store.ProfilePath);

        store.MoveTempFileForTests = (_, _, _) => throw new IOException("simulirana napaka premika");
        var second = first with { SelectedSkinId = "skin-zelena", UpdatedAtUtc = FixedNow.AddMinutes(2) };

        var save = await store.SaveAsync(second);

        Assert.True(save.IsFailure);
        Assert.Contains("shraniti", save.Error, StringComparison.Ordinal);
        Assert.Equal(oldContent, await File.ReadAllTextAsync(store.ProfilePath));
        Assert.False(File.Exists(store.TempProfilePath));
    }

    [Fact]
    public async Task NapacenJson_SePreimenujeVBackupInUstvariNovProfil()
    {
        using var temp = new TempDirectory();
        var time = new FakeTimeProvider(FixedNow);
        var store = new JsonProgressStore(temp.Path, time);
        await File.WriteAllTextAsync(store.ProfilePath, "{ to ni veljaven json", Encoding.UTF8);

        var result = await store.LoadAsync();

        Assert.True(result.IsSuccess, result.Error);
        Assert.True(result.Value.CorruptionRecovered);
        Assert.True(result.Value.IsNew);
        var expectedBackup = Path.Combine(temp.Path, "profile.corrupt-20261229T123456789Z.json");
        Assert.Equal(expectedBackup, result.Value.CorruptBackupPath);
        Assert.True(File.Exists(expectedBackup));
        Assert.Equal("{ to ni veljaven json", await File.ReadAllTextAsync(expectedBackup));
        Assert.Equal(ProgressionService.CreateNew(time), result.Value.Profile);
        var reloaded = await new JsonProgressStore(temp.Path, time).LoadAsync();
        Assert.True(reloaded.IsSuccess);
        Assert.False(reloaded.Value.CorruptionRecovered);
        Assert.False(reloaded.Value.IsNew);
        Assert.Equal(result.Value.Profile, reloaded.Value.Profile);
    }

    [Fact]
    public async Task NapacnaRazlicicaSheme_SeObnovi()
    {
        using var temp = new TempDirectory();
        var time = new FakeTimeProvider(FixedNow);
        var store = new JsonProgressStore(temp.Path, time);
        var profile = ProgressionService.CreateNew(time) with { SchemaVersion = 2 };
        var json = JsonSerializer.Serialize(profile, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
        });
        await File.WriteAllTextAsync(store.ProfilePath, json);

        var result = await store.LoadAsync();

        Assert.True(result.IsSuccess, result.Error);
        Assert.True(result.Value.CorruptionRecovered);
        Assert.True(File.Exists(result.Value.CorruptBackupPath!));
        Assert.Equal(1, result.Value.Profile.SchemaVersion);
        Assert.Empty(result.Value.Profile.CompletedLevels);
        Assert.Equal("skin-zelena", result.Value.Profile.SelectedSkinId);
    }

    [Fact]
    public async Task NeveljavnaVsebinaProfila_SeObnovi()
    {
        using var temp = new TempDirectory();
        var time = new FakeTimeProvider(FixedNow);
        var store = new JsonProgressStore(temp.Path, time);
        await File.WriteAllTextAsync(
            store.ProfilePath,
            """{"schemaVersion":1,"completedLevels":[1],"bestScores":{"1":10},"unlockedLevels":[1,2],"unlockedSkins":["skin-zelena"],"selectedSkin":"skin-carska","updatedAtUtc":"2026-12-29T12:00:00+00:00"}""");

        var result = await store.LoadAsync();

        Assert.True(result.IsSuccess, result.Error);
        Assert.True(result.Value.CorruptionRecovered);
        Assert.Equal("skin-zelena", result.Value.Profile.SelectedSkinId);

        await File.WriteAllTextAsync(store.ProfilePath, "null");
        var second = await new JsonProgressStore(temp.Path, time).LoadAsync();
        Assert.True(second.IsSuccess);
        Assert.True(second.Value.CorruptionRecovered);
    }

    [Fact]
    public async Task CeVarnostneKopijeNiMogoceUstvariti_VrneNapako()
    {
        using var temp = new TempDirectory();
        var time = new FakeTimeProvider(FixedNow);
        var store = new JsonProgressStore(temp.Path, time);
        await File.WriteAllTextAsync(store.ProfilePath, "{ pokvarjeno");
        var backupPath = Path.Combine(temp.Path, "profile.corrupt-20261229T123456789Z.json");
        Directory.CreateDirectory(backupPath);

        var result = await store.LoadAsync();

        Assert.True(result.IsFailure);
        Assert.Contains("varnostno kopijo", result.Error, StringComparison.Ordinal);
        Assert.True(File.Exists(store.ProfilePath));
        Assert.Equal("{ pokvarjeno", await File.ReadAllTextAsync(store.ProfilePath));
    }

    [Fact]
    public async Task ShranjevanjeObNeveljavniPoti_VrneNapako()
    {
        using var temp = new TempDirectory();
        var blocker = Path.Combine(temp.Path, "ni-imnenik");
        await File.WriteAllTextAsync(blocker, "datoteka");
        var store = new JsonProgressStore(blocker, new FakeTimeProvider(FixedNow));

        var save = await store.SaveAsync(ProgressionService.CreateNew(new FakeTimeProvider(FixedNow)));
        Assert.True(save.IsFailure);

        var load = await store.LoadAsync();
        Assert.True(load.IsFailure);
    }

    [Fact]
    public async Task KacaDataDir_PreglasiPotInDelujeZKonfiguriranimCasom()
    {
        using var temp = new TempDirectory();
        var previous = Environment.GetEnvironmentVariable(ProfilePaths.DataDirectoryEnvironmentVariable);
        try
        {
            Environment.SetEnvironmentVariable(ProfilePaths.DataDirectoryEnvironmentVariable, temp.Path);

            Assert.Equal(temp.Path, ProfilePaths.GetDataDirectory());
            Assert.Equal(Path.Combine(temp.Path, "profile.json"), ProfilePaths.GetProfilePath());

            var time = new FakeTimeProvider(FixedNow);
            var store = new JsonProgressStore(timeProvider: time);
            var result = await store.LoadAsync();
            Assert.True(result.IsSuccess, result.Error);
            Assert.Equal(Path.Combine(temp.Path, "profile.json"), store.ProfilePath);
            Assert.True(File.Exists(Path.Combine(temp.Path, "profile.json")));
        }
        finally
        {
            Environment.SetEnvironmentVariable(ProfilePaths.DataDirectoryEnvironmentVariable, previous);
        }
    }

    [Fact]
    public void ProfilnePoti_PoPlatformah()
    {
        static string? NoEnv(string _) => null;

        var linux = ProfilePaths.ResolveDataDirectory(NoEnv, isWindows: false, isMacOs: false, "/home/ana", "/x");
        Assert.Equal(Path.Combine("/home/ana", ".local", "share", "kaca"), linux);

        var linuxXdg = ProfilePaths.ResolveDataDirectory(
            name => name == "XDG_DATA_HOME" ? "/podatki" : null,
            isWindows: false,
            isMacOs: false,
            "/home/ana",
            "/x");
        Assert.Equal(Path.Combine("/podatki", "kaca"), linuxXdg);

        var mac = ProfilePaths.ResolveDataDirectory(NoEnv, isWindows: false, isMacOs: true, "/Users/ana", "/x");
        Assert.Equal(Path.Combine("/Users/ana", "Library", "Application Support", "Kaca"), mac);

        var windows = ProfilePaths.ResolveDataDirectory(NoEnv, isWindows: true, isMacOs: false, @"C:\Users\Ana", @"C:\Users\Ana\AppData\Local");
        Assert.Equal(Path.Combine(@"C:\Users\Ana\AppData\Local", "Kaca"), windows);

        var windowsFallback = ProfilePaths.ResolveDataDirectory(NoEnv, isWindows: true, isMacOs: false, @"C:\Users\Ana", "");
        Assert.Equal(Path.Combine(@"C:\Users\Ana", "AppData", "Local", "Kaca"), windowsFallback);

        var overridden = ProfilePaths.ResolveDataDirectory(
            name => name == "KACA_DATA_DIR" ? "  /moj/podatki  " : null,
            isWindows: true,
            isMacOs: true,
            "/home/ana",
            "/x");
        Assert.Equal("/moj/podatki", overridden);
    }

    private sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kaca-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(Path))
                {
                    Directory.Delete(Path, recursive: true);
                }
            }
            catch (IOException)
            {
                // Najboljše prizadevanje pri čiščenju začasnega imenika.
            }
        }
    }
}
