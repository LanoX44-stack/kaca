using Kaca.Cli.Input;
using Kaca.Cli.Rendering;
using Kaca.Core.Game;
using Kaca.Core.Random;
using Kaca.Core.Rendering;
using Kaca.Core.Skins;

namespace Kaca.Cli.App;

/// <summary>Kako se je poskus končal z vidika igralne zanke.</summary>
public enum AttemptOutcome
{
    Back = 0,
    Quit = 1,
    LevelCompleted = 2,
}

/// <summary>Rezultat enega zagona igralne zanke.</summary>
public sealed record AttemptResult(
    AttemptOutcome Outcome,
    GameSnapshot Snapshot,
    int FramesRendered,
    int TicksExecuted);

/// <summary>Nastavitve enega poskusa stopnje.</summary>
public sealed record GameLoopOptions
{
    public required SkinDefinition Skin { get; init; }

    /// <summary>Seme za ponovni zagon; isti poskus se po R začne z istim semenom.</summary>
    public required int Seed { get; init; }

    public int? BestScore { get; init; }

    public TimeProvider TimeProvider { get; init; } = TimeProvider.System;

    public RenderOptions RenderOptions { get; init; } = RenderOptions.Default;

    /// <summary>Po potrebi zamenljivo čakanje med frame-i (za deterministične teste).</summary>
    public Func<TimeSpan, CancellationToken, Task>? Delay { get; init; }
}

/// <summary>
/// Igralna zanka pri 60 FPS: vnos bere vsak frame in ga uporabi ob naslednjem ticku,
/// game engine pa stopi s frekvenco <see cref="LevelDefinition.SpeedHz"/>.
/// </summary>
public sealed class GameLoop
{
    public const int FramesPerSecond = 60;

    public async Task<AttemptResult> RunAttemptAsync(
        GameEngine engine,
        IGameRenderer renderer,
        IInputSource input,
        GameLoopOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(options.Skin);

        var time = options.TimeProvider ?? TimeProvider.System;
        var frameInterval = TimeSpan.FromTicks(
            (TimeSpan.TicksPerSecond + (FramesPerSecond / 2)) / FramesPerSecond);
        var speedHz = Math.Max(1, engine.Snapshot.SpeedHz);
        var tickInterval = TimeSpan.FromTicks((TimeSpan.TicksPerSecond + (speedHz / 2)) / speedHz);
        var directionQueue = new Queue<Direction>(2);
        var paused = false;
        var framesRendered = 0;
        var ticksExecuted = 0;

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            input.CancellationToken);

        renderer.Enter();
        try
        {
            input.Begin();

            var startTimestamp = time.GetTimestamp();
            var nextTickAt = TimeSpan.Zero;
            var nextFrameAt = TimeSpan.Zero;

            while (true)
            {
                var elapsed = time.GetElapsedTime(startTimestamp);

                // 1. Vsi razpoložljivi vnosi se preberejo takoj (neblokirajoče), smeri gredo v čakalno vrsto.
                var restarted = false;
                while (input.TryRead(out var key))
                {
                    var command = KeyMapper.Map(key);
                    if (KeyMapper.TryGetDirection(command, out var direction))
                    {
                        if (!paused && engine.Snapshot.Phase == GamePhase.Playing && directionQueue.Count < 2)
                        {
                            directionQueue.Enqueue(direction);
                        }

                        continue;
                    }

                    switch (command)
                    {
                        case GameCommand.Pause:
                            if (engine.Snapshot.Phase == GamePhase.Playing)
                            {
                                paused = !paused;
                                directionQueue.Clear();
                                nextTickAt = elapsed + tickInterval;
                            }

                            break;

                        case GameCommand.Restart:
                            if (paused || engine.Snapshot.Phase == GamePhase.GameOver)
                            {
                                var snapshotBeforeRestart = engine.Snapshot;
                                engine = new GameEngine(
                                    snapshotBeforeRestart.Definition,
                                    snapshotBeforeRestart.Layout,
                                    new SeededRandomSource(options.Seed));
                                directionQueue.Clear();
                                paused = false;
                                startTimestamp = time.GetTimestamp();
                                nextTickAt = TimeSpan.Zero;
                                nextFrameAt = TimeSpan.Zero;
                                elapsed = time.GetElapsedTime(startTimestamp);
                                restarted = true;
                            }

                            break;

                        case GameCommand.Back:
                            return new AttemptResult(
                                AttemptOutcome.Back,
                                engine.Snapshot,
                                framesRendered,
                                ticksExecuted);

                        case GameCommand.Quit:
                            return new AttemptResult(
                                AttemptOutcome.Quit,
                                engine.Snapshot,
                                framesRendered,
                                ticksExecuted);

                        default:
                            break;
                    }
                }

                if (restarted)
                {
                    elapsed = time.GetElapsedTime(startTimestamp);
                }

                // 2. Tick(i) po urniku SpeedHz; največ 2 nadoknadna ticka na frame.
                var phase = engine.Snapshot.Phase;
                if (!paused && phase == GamePhase.Playing)
                {
                    var catchUp = 0;
                    while (elapsed >= nextTickAt && catchUp < 2)
                    {
                        var turn = directionQueue.Count > 0 ? directionQueue.Dequeue() : (Direction?)null;
                        engine.Step(turn is { } nextDirection
                            ? GameInput.TurnTo(nextDirection)
                            : GameInput.None);
                        catchUp++;
                        ticksExecuted++;
                        nextTickAt += tickInterval;
                        phase = engine.Snapshot.Phase;
                        if (phase != GamePhase.Playing)
                        {
                            break;
                        }
                    }

                    if (phase == GamePhase.Playing && elapsed >= nextTickAt)
                    {
                        // Zamujene ticke preskočimo, da ne nastane spirala nadoknadovanja.
                        nextTickAt = elapsed + tickInterval;
                    }
                }

                // 3. Izris enega frame-a (natanko en klic Draw na frame).
                var snapshot = engine.Snapshot;
                var buffer = RenderBuffer.FromSnapshot(snapshot, options.Skin, options.RenderOptions);
                var hud = HudModel.FromSnapshot(snapshot, options.Skin, options.BestScore, paused);
                renderer.Draw(buffer, hud);
                framesRendered++;

                if (snapshot.Phase == GamePhase.LevelCompleted)
                {
                    return new AttemptResult(
                        AttemptOutcome.LevelCompleted,
                        snapshot,
                        framesRendered,
                        ticksExecuted);
                }

                // 4. Čakanje do naslednjega frame-a (60 FPS).
                var now = time.GetElapsedTime(startTimestamp);
                nextFrameAt += frameInterval;
                if (nextFrameAt < now - frameInterval)
                {
                    nextFrameAt = now;
                }

                var delay = nextFrameAt - now;
                if (delay > TimeSpan.Zero)
                {
                    await WaitAsync(delay, time, options.Delay, linked.Token).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException) when (linked.IsCancellationRequested)
        {
            return new AttemptResult(
                AttemptOutcome.Quit,
                engine.Snapshot,
                framesRendered,
                ticksExecuted);
        }
        finally
        {
            try
            {
                input.End();
            }
            finally
            {
                renderer.Leave();
            }
        }
    }

    private static Task WaitAsync(
        TimeSpan delay,
        TimeProvider timeProvider,
        Func<TimeSpan, CancellationToken, Task>? delayOverride,
        CancellationToken cancellationToken)
    {
        if (delayOverride is not null)
        {
            return delayOverride(delay, cancellationToken);
        }

        return Task.Delay(delay, timeProvider, cancellationToken);
    }
}
