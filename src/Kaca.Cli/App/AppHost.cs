using Kaca.Cli.Input;
using Kaca.Cli.Rendering;
using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Progression;
using Kaca.Core.Random;
using Kaca.Core.Rendering;
using Kaca.Core.Skins;

namespace Kaca.Cli.App;

/// <summary>Nastavitve zagona aplikacije.</summary>
public sealed record AppHostOptions
{
    public bool AsciiMode { get; init; }

    /// <summary>Seme za hrano; null pomeni naključno seme ob zagonu.</summary>
    public int? Seed { get; init; }

    public TimeProvider TimeProvider { get; init; } = TimeProvider.System;

    /// <summary>Čakanje med frame-i igre (za deterministične teste).</summary>
    public Func<TimeSpan, CancellationToken, Task>? Delay { get; init; }

    /// <summary>Čakanje med anketiranjem tipkovnice v menijih (za deterministične teste).</summary>
    public Func<CancellationToken, Task>? PollDelay { get; init; }
}

/// <summary>Izvede en poskus stopnje; privzeta implementacija je <see cref="GameLoop"/>.</summary>
public interface IGameSessionRunner
{
    Task<AttemptResult> RunAsync(
        GameEngine engine,
        IGameRenderer renderer,
        IInputSource input,
        GameLoopOptions options,
        CancellationToken cancellationToken);
}

/// <summary>Privzeta izvedba poskusa prek igralne zanke pri 60 FPS.</summary>
public sealed class GameLoopSessionRunner : IGameSessionRunner
{
    private readonly GameLoop _loop = new();

    public Task<AttemptResult> RunAsync(
        GameEngine engine,
        IGameRenderer renderer,
        IInputSource input,
        GameLoopOptions options,
        CancellationToken cancellationToken)
    {
        return _loop.RunAttemptAsync(engine, renderer, input, options, cancellationToken);
    }
}

/// <summary>
/// Najvišji nivo aplikacije: naloži profil, vodi menije in igralne poskuse,
/// shranjuje napredek ter poskrbi za čiščenje terminala ob vsakem izhodu.
/// </summary>
public sealed class AppHost
{
    private readonly IProgressStore _store;
    private readonly IInputSource _input;
    private readonly IGameRenderer _renderer;
    private readonly AppHostOptions _options;
    private readonly IGameSessionRunner _sessionRunner;
    private readonly TimeProvider _timeProvider;
    private MenuController? _controller;

    public AppHost(
        IProgressStore store,
        IInputSource input,
        IGameRenderer renderer,
        AppHostOptions? options = null,
        IGameSessionRunner? sessionRunner = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(renderer);
        _store = store;
        _input = input;
        _renderer = renderer;
        _options = options ?? new AppHostOptions();
        _sessionRunner = sessionRunner ?? new GameLoopSessionRunner();
        _timeProvider = _options.TimeProvider ?? TimeProvider.System;
    }

    public async Task<int> RunAsync(CancellationToken cancellationToken = default)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            _input.CancellationToken);

        _renderer.Enter();
        try
        {
            _input.Begin();

            var loaded = await _store.LoadAsync(linked.Token).ConfigureAwait(false);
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
                profile = ProgressionService.CreateNew(_timeProvider);
                loadNotice = $"Profila ni bilo mogoče naložiti ({loaded.Error}); nadaljujem z novim profilom.";
            }

            _controller = new MenuController(profile, _options.AsciiMode, _timeProvider);
            if (loaded.IsSuccess && loaded.Value.IsNew)
            {
                // Nov profil je shramba že shranila; meni le prikaže začetno stanje.
            }

            if (corruptedBackup is not null || (loaded.IsSuccess && loaded.Value.CorruptionRecovered))
            {
                _controller.SetCorruptionNotice(corruptedBackup);
            }

            if (loadNotice is not null)
            {
                _controller.SetNotice(loadNotice);
            }

            var seed = _options.Seed ?? Random.Shared.Next();
            RenderCurrentScreen();

            while (!linked.IsCancellationRequested)
            {
                var hadInput = false;
                while (_input.TryRead(out var key))
                {
                    hadInput = true;
                    var command = KeyMapper.Map(key);
                    if (command == GameCommand.None)
                    {
                        continue;
                    }

                    var response = _controller.Handle(command);
                    if (response.Action == MenuAction.Quit)
                    {
                        return 0;
                    }

                    if (response.ProfileChanged)
                    {
                        await SaveProfileAsync(linked.Token).ConfigureAwait(false);
                    }

                    if (response.Action == MenuAction.StartLevel && response.LevelNumber is { } level)
                    {
                        var attempt = await RunLevelAsync(level, seed, linked.Token).ConfigureAwait(false);
                        if (attempt.Outcome == AttemptOutcome.Quit)
                        {
                            return 0;
                        }

                        if (attempt.Outcome == AttemptOutcome.LevelCompleted)
                        {
                            await CompleteLevelAsync(level, attempt.Snapshot.Score, linked.Token)
                                .ConfigureAwait(false);
                        }
                        else
                        {
                            _controller.ShowMainMenu();
                        }
                    }

                    RenderCurrentScreen();
                    if (linked.IsCancellationRequested)
                    {
                        return 0;
                    }
                }

                if (!hadInput)
                {
                    var delay = _options.PollDelay
                        ?? (token => Task.Delay(TimeSpan.FromMilliseconds(16), _timeProvider, token));
                    await delay(linked.Token).ConfigureAwait(false);
                }
            }

            return 0;
        }
        catch (OperationCanceledException) when (linked.IsCancellationRequested)
        {
            return 0;
        }
        finally
        {
            try
            {
                _input.End();
            }
            finally
            {
                _renderer.Leave();
            }
        }
    }

    private async Task<AttemptResult> RunLevelAsync(int level, int seed, CancellationToken cancellationToken)
    {
        var definition = LevelCatalog.Get(level);
        var layout = LevelBuilder.Build(definition);
        var engine = new GameEngine(definition, layout, new SeededRandomSource(seed));
        var skin = SkinCatalog.FindById(_controller!.Profile.SelectedSkinId)
            ?? SkinCatalog.GetById(SkinCatalog.StartingSkinId);
        int? bestScore = _controller.Profile.BestScores.TryGetValue(level, out var best)
            ? best
            : null;

        var loopOptions = new GameLoopOptions
        {
            Skin = skin,
            Seed = seed,
            BestScore = bestScore,
            TimeProvider = _timeProvider,
            RenderOptions = new RenderOptions(_options.AsciiMode),
            Delay = _options.Delay,
        };

        return await _sessionRunner
            .RunAsync(engine, _renderer, _input, loopOptions, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task CompleteLevelAsync(int level, int score, CancellationToken cancellationToken)
    {
        var progression = ProgressionService.ApplyLevelCompleted(
            _controller!.Profile,
            level,
            score,
            _timeProvider);
        var save = await _store.SaveAsync(progression.Profile, cancellationToken).ConfigureAwait(false);
        _controller.ApplyProfile(progression.Profile);
        _controller.ShowLevelCompletion(
            level,
            score,
            progression,
            save.IsSuccess ? null : save.Error);
    }

    private async Task SaveProfileAsync(CancellationToken cancellationToken)
    {
        var save = await _store.SaveAsync(_controller!.Profile, cancellationToken).ConfigureAwait(false);
        if (save.IsFailure)
        {
            _controller.SetNotice($"Shranjevanje ni uspelo: {save.Error}");
        }
    }

    private void RenderCurrentScreen()
    {
        _renderer.DrawText(_controller!.Screen);
    }
}
