using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Kaca.Core.Common;
using Kaca.Core.Progression;

namespace Kaca.Core.Storage;

/// <summary>
/// Trajna shramba profila v JSON datoteki z atomskim zapisom prek profile.json.tmp in varnim okrevanjem
/// po poškodovani datoteki (preimenovanje v profile.corrupt-&lt;UTC čas&gt;.json).
/// &lt;/summary&gt;
public sealed class JsonProgressStore : IProgressStore
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    private readonly string _profilePath;
    private readonly TimeProvider _timeProvider;

    public JsonProgressStore(string? dataDirectory = null, TimeProvider? timeProvider = null)
    {
        var directory = string.IsNullOrWhiteSpace(dataDirectory)
            ? ProfilePaths.GetDataDirectory()
            : dataDirectory;
        _profilePath = Path.Combine(directory, ProfilePaths.ProfileFileName);
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public string ProfilePath => _profilePath;

    public string TempProfilePath => _profilePath + ".tmp";

    /// <summary>Testni kavelj: nadomesti končni premik začasne datoteke čez ciljno.&lt;/summary&gt;
    internal Func<string, string, CancellationToken, Task>? MoveTempFileForTests { get; set; }

    public async Task<Result<ProfileLoadResult>> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var directory = Path.GetDirectoryName(_profilePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            if (!File.Exists(_profilePath))
            {
                return await CreateFreshProfileAsync(isNew: true, cancellationToken);
            }

            string json;
            try
            {
                json = await File.ReadAllTextAsync(_profilePath, cancellationToken);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return Result<ProfileLoadResult>.Fail($"Profila ni bilo mogoče prebrati: {ex.Message}");
            }
            catch (DecoderFallbackException ex)
            {
                return await RecoverFromCorruptionAsync(ex.Message, cancellationToken);
            }

            PlayerProfile? profile;
            try
            {
                profile = JsonSerializer.Deserialize<PlayerProfile>(json, JsonOptions);
            }
            catch (JsonException ex)
            {
                return await RecoverFromCorruptionAsync(ex.Message, cancellationToken);
            }
            catch (NotSupportedException ex)
            {
                return await RecoverFromCorruptionAsync(ex.Message, cancellationToken);
            }

            var validation = ValidateLoadedProfile(profile);
            if (validation.IsFailure)
            {
                return await RecoverFromCorruptionAsync(validation.Error, cancellationToken);
            }

            return Result<ProfileLoadResult>.Ok(new ProfileLoadResult(validation.Value));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Result<ProfileLoadResult>.Fail($"Profila ni bilo mogoče naložiti: {ex.Message}");
        }
    }

    public async Task<Result> SaveAsync(PlayerProfile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var tempPath = TempProfilePath;
        try
        {
            var directory = Path.GetDirectoryName(_profilePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(profile, JsonOptions);
            var bytes = Encoding.UTF8.GetBytes(json);

            await using (var stream = new FileStream(
                tempPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await stream.WriteAsync(bytes, cancellationToken);
                await stream.FlushAsync(cancellationToken);
                stream.Flush(flushToDisk: true);
            }

            if (MoveTempFileForTests is not null)
            {
                await MoveTempFileForTests(tempPath, _profilePath, cancellationToken);
            }
            else
            {
                File.Move(tempPath, _profilePath, overwrite: true);
            }

            return Result.Ok();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            TryDeleteTemp(tempPath);
            return Result.Fail($"Profila ni bilo mogoče shraniti: {ex.Message}");
        }
    }

    private async Task<Result<ProfileLoadResult>> CreateFreshProfileAsync(bool isNew, CancellationToken cancellationToken)
    {
        var fresh = ProgressionService.CreateNew(_timeProvider);
        var save = await SaveAsync(fresh, cancellationToken);
        if (save.IsFailure)
        {
            return Result<ProfileLoadResult>.Fail(save.Error);
        }

        return Result<ProfileLoadResult>.Ok(new ProfileLoadResult(fresh, IsNew: isNew));
    }

    private async Task<Result<ProfileLoadResult>> RecoverFromCorruptionAsync(string reason, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_profilePath) ?? string.Empty;
        var timestamp = _timeProvider.GetUtcNow().UtcDateTime.ToString("yyyyMMdd'T'HHmmssfff'Z'", System.Globalization.CultureInfo.InvariantCulture);
        var backupPath = Path.Combine(directory, $"profile.corrupt-{timestamp}.json");

        try
        {
            File.Move(_profilePath, backupPath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Result<ProfileLoadResult>.Fail(
                $"Poškodovanega profila ni bilo mogoče shraniti v varnostno kopijo ({reason}): {ex.Message}");
        }

        var fresh = ProgressionService.CreateNew(_timeProvider);
        var save = await SaveAsync(fresh, cancellationToken);
        if (save.IsFailure)
        {
            return Result<ProfileLoadResult>.Fail(save.Error);
        }

        return Result<ProfileLoadResult>.Ok(new ProfileLoadResult(
            fresh,
            IsNew: true,
            CorruptionRecovered: true,
            CorruptBackupPath: backupPath));
    }

    private static Result<PlayerProfile> ValidateLoadedProfile(PlayerProfile? profile)
    {
        if (profile is null)
        {
            return Result<PlayerProfile>.Fail("Profil je prazen.");
        }

        if (profile.SchemaVersion != PlayerProfile.CurrentSchemaVersion)
        {
            return Result<PlayerProfile>.Fail($"Nepodprta različica profila: {profile.SchemaVersion}.");
        }

        if (profile.CompletedLevels is null
            || profile.BestScores is null
            || profile.UnlockedLevels is null
            || profile.UnlockedSkins is null)
        {
            return Result<PlayerProfile>.Fail("Profil ima manjkajoča polja.");
        }

        if (string.IsNullOrWhiteSpace(profile.SelectedSkinId)
            || !profile.UnlockedSkins.Contains(profile.SelectedSkinId))
        {
            return Result<PlayerProfile>.Fail("Izbrani skin ni med odklenjenimi skini.");
        }

        return Result<PlayerProfile>.Ok(profile);
    }

    private static void TryDeleteTemp(string tempPath)
    {
        try
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Čiščenje začasne datoteke je najboljše prizadevanje; napaka shranjevanja je že zabeležena.
        }
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
