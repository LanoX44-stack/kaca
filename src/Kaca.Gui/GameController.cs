using Kaca.Cli.App;
using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Progression;
using Kaca.Core.Skins;
using Kaca.Core.Storage;

namespace Kaca.Gui;

/// <summary>
/// Povezuje grafični vmesnik z obstoječim jedrom: meniji (<see cref="MenuController"/>),
/// igralne seje (<see cref="GameSession"/>), napredek (<see cref="ProgressionService"/>)
/// in shrambo (<see cref="JsonProgressStore"/>). Vse metode, razen <see cref="InitializeAsync"/>,
/// se kličejo na niti vmesnika; shranjevanje poteka v ozadju.
/// </summary>
public sealed class GameController
{
    private readonly JsonProgressStore _store = new();
    private readonly TimeProvider _time = TimeProvider.System;
    private readonly SemaphoreSlim _saveLock = new(1, 1);
    private readonly int _seed;
    private readonly bool _demo;
    private string? _pendingNotice;
    private MenuController _menu;
    private GameSession? _session;

    public GameController(int? seed = null, bool demo = false)
    {
        _demo = demo;
        _seed = seed ?? (demo ? 12345 : Random.Shared.Next());
        _menu = new MenuController(ProgressionService.CreateNew(_time), asciiMode: false, _time);
    }

    public MenuController Menu => _menu;

    public GameSession? Session => _session;

    public bool InGame => _session is not null;

    public bool IsDemo => _demo;

    public event Action? ExitRequested;

    public async Task InitializeAsync(string? demo = null)
    {
        if (!string.IsNullOrWhiteSpace(demo))
        {
            SetupDemo(demo);
            return;
        }

        var loaded = await _store.LoadAsync().ConfigureAwait(false);
        PlayerProfile profile;
        string? corruptedBackup = null;
        string? loadNotice = null;
        if (loaded.IsSuccess)
        {
            profile = loaded.Value.Profile;
            if (loaded.Value.CorruptionRecovered)
            {
                corruptedBackup = loaded.Value.CorruptBackupPath;
            }
        }
        else
        {
            profile = ProgressionService.CreateNew(_time);
            loadNotice = $"Profila ni bilo mogoče naložiti ({loaded.Error}); nadaljujem z novim profilom.";
        }

        _menu = new MenuController(profile, asciiMode: false, _time);
        if (corruptedBackup is not null || (loaded.IsSuccess && loaded.Value.CorruptionRecovered))
        {
            _menu.SetCorruptionNotice(corruptedBackup);
        }

        if (loadNotice is not null)
        {
            _menu.SetNotice(loadNotice);
        }
    }

    public void HandleMenuCommand(GameCommand command)
    {
        if (_menu.Kind == MenuScreenKind.FinalEnding && command == GameCommand.Confirm)
        {
            command = GameCommand.Back;
        }

        var response = _menu.Handle(command);
        if (response.Action == MenuAction.Quit)
        {
            ExitRequested?.Invoke();
            return;
        }

        if (response.Action == MenuAction.StartLevel && response.LevelNumber is { } level)
        {
            StartLevel(level);
        }

        if (response.ProfileChanged && !_demo)
        {
            StartSave(_menu.Profile);
        }
    }

    public void HandleGameCommand(GameCommand command)
    {
        if (_session is null)
        {
            return;
        }

        switch (command)
        {
            case GameCommand.Up:
                _session.TryQueueDirection(Direction.Up);
                break;
            case GameCommand.Down:
                _session.TryQueueDirection(Direction.Down);
                break;
            case GameCommand.Left:
                _session.TryQueueDirection(Direction.Left);
                break;
            case GameCommand.Right:
                _session.TryQueueDirection(Direction.Right);
                break;
            case GameCommand.Pause:
                _session.TogglePause();
                break;
            case GameCommand.Restart:
                _session.Restart();
                break;
            case GameCommand.Back:
                _session = null;
                _menu.ShowMainMenu();
                break;
            case GameCommand.Quit:
                ExitRequested?.Invoke();
                break;
            default:
                break;
        }
    }

    public void SelectMainMenu(int index) => _menu.SelectMainMenu(index);

    public void SelectLevel(int index) => _menu.SelectLevel(index);

    public void SelectSkin(int index) => _menu.SelectSkin(index);

    /// <summary>Prevzame sporočila, ki jih je v ozadju pripravilo shranjevanje (kliče UI vsako sliko).</summary>
    public void PollBackground()
    {
        var notice = Interlocked.Exchange(ref _pendingNotice, null);
        if (notice is not null)
        {
            _menu.SetNotice(notice);
        }
    }

    /// <summary>Napreduje igro za eno sliko (pokliče UI časovnik).</summary>
    public void Tick(double deltaSeconds)
    {
        PollBackground();
        if (_session is null)
        {
            return;
        }

        var session = _session;
        session.Advance(deltaSeconds, out var completed);
        if (!completed)
        {
            return;
        }

        _session = null;
        CompleteLevel(session);
    }

    private void StartLevel(int level)
    {
        var skin = SkinCatalog.FindById(_menu.Profile.SelectedSkinId)
            ?? SkinCatalog.GetById(SkinCatalog.StartingSkinId);
        int? best = _menu.Profile.BestScores.TryGetValue(level, out var value) ? value : null;
        _session = new GameSession(level, _seed, skin, best);
    }

    private void CompleteLevel(GameSession session)
    {
        var snapshot = session.Snapshot;
        var progression = ProgressionService.ApplyLevelCompleted(
            _menu.Profile,
            snapshot.LevelNumber,
            snapshot.Score,
            _time);
        _menu.ApplyProfile(progression.Profile);
        _menu.ShowLevelCompletion(snapshot.LevelNumber, snapshot.Score, progression, null);

        if (!_demo)
        {
            StartSave(progression.Profile);
        }
    }

    private void StartSave(PlayerProfile profile)
    {
        _ = Task.Run(async () =>
        {
            await _saveLock.WaitAsync().ConfigureAwait(false);
            try
            {
                var save = await _store.SaveAsync(profile).ConfigureAwait(false);
                if (save.IsFailure)
                {
                    _pendingNotice = $"Shranjevanje ni uspelo: {save.Error}";
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _pendingNotice = $"Shranjevanje ni uspelo: {ex.Message}";
            }
            finally
            {
                _saveLock.Release();
            }
        });
    }

    // ---------------------------------------------------------------------
    // Razvojni predogledi (--demo): ne berejo in ne pišejo profila.
    // ---------------------------------------------------------------------

    private void SetupDemo(string demo)
    {
        var parts = demo.Split(':', 2);
        var screen = parts[0].Trim().ToLowerInvariant();
        var argument = parts.Length > 1 && int.TryParse(parts[1], out var parsed) ? parsed : 0;

        int completedBefore;
        switch (screen)
        {
            case "final":
                completedBefore = 8;
                break;
            case "complete":
                completedBefore = Math.Clamp(argument - 1, 0, 8);
                break;
            case "game":
                completedBefore = Math.Clamp(argument - 1, 0, 8);
                break;
            default:
                completedBefore = 4;
                break;
        }

        var profile = ProgressionService.CreateNew(_time);
        for (var level = 1; level <= completedBefore; level++)
        {
            var score = 10 * level * (level + 3) + 40;
            profile = ProgressionService.ApplyLevelCompleted(profile, level, score, _time).Profile;
        }

        var highestSkin = SkinCatalog.All
            .Where(skin => profile.UnlockedSkins.Contains(skin.Id))
            .OrderByDescending(skin => skin.Tier)
            .First();
        profile = ProgressionService.SelectSkin(profile, highestSkin.Id, _time).Profile;
        _menu = new MenuController(profile, asciiMode: false, _time);

        switch (screen)
        {
            case "levels":
                _menu.Handle(GameCommand.Down);
                _menu.Handle(GameCommand.Confirm);
                break;
            case "skins":
                _menu.Handle(GameCommand.Down);
                _menu.Handle(GameCommand.Down);
                _menu.Handle(GameCommand.Confirm);
                break;
            case "howto":
                _menu.Handle(GameCommand.Down);
                _menu.Handle(GameCommand.Down);
                _menu.Handle(GameCommand.Down);
                _menu.Handle(GameCommand.Confirm);
                break;
            case "reset":
                for (var i = 0; i < 4; i++)
                {
                    _menu.Handle(GameCommand.Down);
                }

                _menu.Handle(GameCommand.Confirm);
                break;
            case "game":
                StartLevel(Math.Clamp(argument, 1, LevelCatalog.Count));
                break;
            case "complete":
                var level = Math.Clamp(argument, 1, LevelCatalog.Count);
                var score = 10 * level * 7 + 50 * level;
                var progression = ProgressionService.ApplyLevelCompleted(_menu.Profile, level, score, _time);
                _menu.ApplyProfile(progression.Profile);
                _menu.ShowLevelCompletion(level, score, progression, null);
                break;
            case "final":
                var finalProgression = ProgressionService.ApplyLevelCompleted(_menu.Profile, 9, 1400, _time);
                _menu.ApplyProfile(finalProgression.Profile);
                _menu.ShowLevelCompletion(9, 1400, finalProgression, null);
                break;
            default:
                break;
        }
    }
}
