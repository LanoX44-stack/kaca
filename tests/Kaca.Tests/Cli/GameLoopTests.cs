using Kaca.Cli.App;
using Kaca.Cli.Input;
using Kaca.Cli.Rendering;
using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Random;
using Kaca.Core.Rendering;
using Kaca.Core.Skins;

namespace Kaca.Tests.Cli;

public sealed class GameLoopTests
{
    private static readonly SkinDefinition DefaultSkin = SkinCatalog.GetById(SkinCatalog.StartingSkinId);

    [Fact]
    public async Task Vnos_JeRegistriranTakojInUporabljenObNaslednjemTicku()
    {
        var time = new ManualTimeProvider();
        var definition = Definition(speedHz: 4);
        var engine = new GameEngine(definition, LevelLayout.Empty, new SeededRandomSource(7));
        var input = new ScriptedInputSource(time);
        input.Add(TimeSpan.FromMilliseconds(10), ConsoleKey.UpArrow);
        input.Add(TimeSpan.FromMilliseconds(300), ConsoleKey.Escape);
        var renderer = new FakeRenderer { Clock = () => time.Elapsed };

        var result = await RunAsync(engine, renderer, input, time, seed: 7);

        Assert.Equal(AttemptOutcome.Back, result.Outcome);
        Assert.Equal(new Position(6, 4), result.Snapshot.Head);
        Assert.NotNull(input.ConsumedAt);
        Assert.True(input.ConsumedAt <= TimeSpan.FromMilliseconds(50), $"Vnos registriran po {input.ConsumedAt}.");
        Assert.True(renderer.Frames.Count >= 17, "Zanka ne sme zamrzniti do ticka.");

        // Do prvega ticka (0,25 s) se položaj glave ne spremeni zaradi vnosa.
        var beforeTick = renderer.Times.Zip(renderer.Frames)
            .Where(pair => pair.First > TimeSpan.FromMilliseconds(10) && pair.First < TimeSpan.FromMilliseconds(245))
            .ToList();
        Assert.NotEmpty(beforeTick);
        Assert.All(beforeTick, pair => Assert.Equal(new Position(6, 5), pair.Second.Head));

        var afterTick = renderer.Times.Zip(renderer.Frames)
            .First(pair => pair.First >= TimeSpan.FromMilliseconds(250));
        Assert.Equal(new Position(6, 4), afterTick.Second.Head);
        Assert.True(afterTick.First < TimeSpan.FromMilliseconds(300));
    }

    [Theory]
    [InlineData(4, 8)]
    [InlineData(6, 12)]
    [InlineData(8, 16)]
    [InlineData(12, 24)]
    public async Task Cadence_Zanke_ZaVseHitrosti(int speedHz, int expectedTicks)
    {
        var time = new ManualTimeProvider();
        var definition = Definition(speedHz);
        var engine = new GameEngine(definition, LevelLayout.Empty, new SeededRandomSource(1));
        var input = new ScriptedInputSource(time);
        input.Add(TimeSpan.FromSeconds(2), ConsoleKey.Escape);
        var renderer = new FakeRenderer();

        var result = await RunAsync(engine, renderer, input, time, seed: 1);

        Assert.Equal(AttemptOutcome.Back, result.Outcome);
        Assert.InRange(result.TicksExecuted, expectedTicks - 1, expectedTicks + 1);
        Assert.Equal(expectedTicks, result.TicksExecuted);
        Assert.InRange(result.FramesRendered, 115, 125);
        Assert.Equal(120, result.FramesRendered);
    }

    [Fact]
    public async Task Pavza_UstaviTickInPolozaj_TerPoNadaljevanjuNiPreskokaCasa()
    {
        var time = new ManualTimeProvider();
        var definition = Definition(speedHz: 4);
        var engine = new GameEngine(definition, LevelLayout.Empty, new SeededRandomSource(3));
        var input = new ScriptedInputSource(time);
        input.Add(TimeSpan.FromMilliseconds(400), ConsoleKey.P);
        input.Add(TimeSpan.FromMilliseconds(2400), ConsoleKey.P);
        input.Add(TimeSpan.FromMilliseconds(3400), ConsoleKey.Escape);
        var renderer = new FakeRenderer { Clock = () => time.Elapsed };

        var result = await RunAsync(engine, renderer, input, time, seed: 3);

        Assert.Equal(AttemptOutcome.Back, result.Outcome);
        var paused = renderer.Times.Zip(renderer.Frames)
            .Where(pair => pair.Second.Paused)
            .ToList();
        Assert.True(paused.Count > 100, $"Med pavzo naj bo ~120 izrisov, bilo jih je {paused.Count}.");
        var pausedTick = paused[0].Second.Tick;
        var pausedHead = paused[0].Second.Head;
        Assert.All(paused, pair =>
        {
            Assert.Equal(pausedTick, pair.Second.Tick);
            Assert.Equal(pausedHead, pair.Second.Head);
        });

        var afterPause = renderer.Times.Zip(renderer.Frames)
            .Where(pair => pair.First >= TimeSpan.FromMilliseconds(3400) - TimeSpan.FromMilliseconds(1000))
            .ToList();
        var resumed = afterPause.First(pair => !pair.Second.Paused);
        Assert.Equal(pausedTick, resumed.Second.Tick);
        Assert.True(resumed.First < TimeSpan.FromMilliseconds(2400) + TimeSpan.FromMilliseconds(100));

        var firstPostResumeTick = afterPause.First(pair => pair.Second.Tick > pausedTick);
        Assert.True(
            firstPostResumeTick.First >= TimeSpan.FromMilliseconds(2400) + TimeSpan.FromMilliseconds(240),
            $"Prvi tick po nadaljevanju je bil prezgodaj: {firstPostResumeTick.First}.");
        Assert.True(
            firstPostResumeTick.First < TimeSpan.FromMilliseconds(2400) + TimeSpan.FromMilliseconds(320),
            $"Prvi tick po nadaljevanju je bil prepozen: {firstPostResumeTick.First}.");
        Assert.InRange(result.TicksExecuted, pausedTick + 2, pausedTick + 4);
    }

    [Fact]
    public async Task PonovniZagonVIzPavze_UporabiIstiSeedInSkin()
    {
        var time = new ManualTimeProvider();
        var definition = Definition(speedHz: 4);
        var engine = new GameEngine(definition, LevelLayout.Empty, new SeededRandomSource(11));
        var initialApple = engine.Snapshot.Apple;
        var input = new ScriptedInputSource(time);
        input.Add(TimeSpan.FromMilliseconds(300), ConsoleKey.P);
        input.Add(TimeSpan.FromMilliseconds(600), ConsoleKey.R);
        input.Add(TimeSpan.FromMilliseconds(800), ConsoleKey.Escape);
        var renderer = new FakeRenderer { Clock = () => time.Elapsed };

        var result = await RunAsync(engine, renderer, input, time, seed: 11);

        Assert.Equal(AttemptOutcome.Back, result.Outcome);
        Assert.Equal(1, result.Snapshot.Tick);
        Assert.Equal(0, result.Snapshot.Score);
        Assert.Equal(GamePhase.Playing, result.Snapshot.Phase);
        Assert.Equal(initialApple, result.Snapshot.Apple);
        Assert.Contains(renderer.Frames, frame => frame.Tick == 2);
        Assert.All(renderer.Frames, frame => Assert.Equal("Zelena", frame.SkinName));
        var afterRestart = renderer.Times.Zip(renderer.Frames)
            .Where(pair => pair.First >= TimeSpan.FromMilliseconds(600))
            .ToList();
        Assert.NotEmpty(afterRestart);
        Assert.All(afterRestart, pair => Assert.Equal(1, pair.Second.Tick));
    }

    [Fact]
    public async Task PonovniZagonObGameOver_ZacneNovoIgro()
    {
        var time = new ManualTimeProvider();
        var definition = Definition(speedHz: 4, EdgeBehavior.Solid);
        var engine = new GameEngine(definition, LevelLayout.Empty, new SeededRandomSource(5));
        engine.Reset(new GameState
        {
            Definition = definition,
            Layout = LevelLayout.Empty,
            Phase = GamePhase.GameOver,
            DeathCause = DeathCause.Wall,
        });
        var input = new ScriptedInputSource(time);
        input.Add(TimeSpan.FromMilliseconds(100), ConsoleKey.R);
        input.Add(TimeSpan.FromMilliseconds(500), ConsoleKey.Escape);
        var renderer = new FakeRenderer { Clock = () => time.Elapsed };

        var result = await RunAsync(engine, renderer, input, time, seed: 5);

        Assert.Equal(AttemptOutcome.Back, result.Outcome);
        Assert.Equal(GamePhase.Playing, result.Snapshot.Phase);
        Assert.Equal(DeathCause.None, result.Snapshot.DeathCause);
        Assert.True(result.Snapshot.Tick >= 1);
        Assert.Contains(renderer.Frames, frame => frame.Phase == GamePhase.GameOver);
        Assert.Contains(renderer.Frames, frame => frame.Phase == GamePhase.Playing);
        Assert.Equal(1, renderer.EnterCount);
        Assert.Equal(1, renderer.LeaveCount);
        Assert.Equal(1, input.BeginCount);
        Assert.Equal(1, input.EndCount);
    }

    [Fact]
    public async Task EscInQ_ObPavziKoncaZankeInPoklicetaLeave()
    {
        foreach (var (key, outcome) in new[]
                 {
                     (ConsoleKey.Escape, AttemptOutcome.Back),
                     (ConsoleKey.Q, AttemptOutcome.Quit),
                 })
        {
            var time = new ManualTimeProvider();
            var definition = Definition(speedHz: 6);
            var engine = new GameEngine(definition, LevelLayout.Empty, new SeededRandomSource(2));
            var input = new ScriptedInputSource(time);
            input.Add(TimeSpan.FromMilliseconds(50), key);
            input.Add(TimeSpan.FromMilliseconds(60), ConsoleKey.P);
            var renderer = new FakeRenderer { Clock = () => time.Elapsed };

            var result = await RunAsync(engine, renderer, input, time, seed: 2);

            Assert.Equal(outcome, result.Outcome);
            Assert.Equal(1, renderer.EnterCount);
            Assert.Equal(1, renderer.LeaveCount);
            Assert.Equal(1, input.BeginCount);
            Assert.Equal(1, input.EndCount);
            Assert.True(time.Elapsed - TimeSpan.FromMilliseconds(50) <= TimeSpan.FromMilliseconds(100));
        }
    }

    [Fact]
    public async Task CtrlC_PrekinitevZanke_KoncaV100msInPocistiTerminal()
    {
        var time = new ManualTimeProvider();
        var definition = Definition(speedHz: 4);
        var engine = new GameEngine(definition, LevelLayout.Empty, new SeededRandomSource(2));
        using var cts = new CancellationTokenSource();
        var input = new ScriptedInputSource(time) { Cancellation = cts.Token };
        var renderer = new FakeRenderer { Clock = () => time.Elapsed };
        var cancelTime = TimeSpan.Zero;

        var options = new GameLoopOptions
        {
            Skin = DefaultSkin,
            Seed = 2,
            TimeProvider = time,
            Delay = (delay, token) =>
            {
                if (time.Elapsed >= TimeSpan.FromMilliseconds(100) && !cts.IsCancellationRequested)
                {
                    cancelTime = time.Elapsed;
                    cts.Cancel();
                }

                token.ThrowIfCancellationRequested();
                time.Advance(delay);
                return Task.CompletedTask;
            },
        };

        var result = await new GameLoop().RunAttemptAsync(engine, renderer, input, options);

        Assert.Equal(AttemptOutcome.Quit, result.Outcome);
        Assert.Equal(1, renderer.EnterCount);
        Assert.Equal(1, renderer.LeaveCount);
        Assert.Equal(1, input.BeginCount);
        Assert.Equal(1, input.EndCount);
        Assert.True(cancelTime > TimeSpan.Zero);
        Assert.True(time.Elapsed - cancelTime <= TimeSpan.FromMilliseconds(100));
    }

    [Fact]
    public async Task IzjemaMedIzrisom_VednoPokliceLeave()
    {
        var time = new ManualTimeProvider();
        var definition = Definition(speedHz: 4);
        var engine = new GameEngine(definition, LevelLayout.Empty, new SeededRandomSource(2));
        var input = new ScriptedInputSource(time);
        var renderer = new FakeRenderer { ThrowOnDraw = true };

        await Assert.ThrowsAsync<InvalidOperationException>(() => RunAsync(engine, renderer, input, time, seed: 2));

        Assert.Equal(1, renderer.EnterCount);
        Assert.Equal(1, renderer.LeaveCount);
        Assert.Equal(1, input.BeginCount);
        Assert.Equal(1, input.EndCount);
    }

    private static LevelDefinition Definition(int speedHz, EdgeBehavior edge = EdgeBehavior.Wrap)
    {
        return new LevelDefinition(
            Number: 2,
            Id: "level-test",
            Name: "Testna stopnja",
            Width: 10,
            Height: 10,
            SpeedHz: speedHz,
            ApplesToWin: 5,
            Edge: edge,
            Mechanics: MechanicSet.None,
            LayoutSeed: 42);
    }

    private static Task<AttemptResult> RunAsync(
        GameEngine engine,
        FakeRenderer renderer,
        ScriptedInputSource input,
        ManualTimeProvider time,
        int seed)
    {
        var options = new GameLoopOptions
        {
            Skin = DefaultSkin,
            Seed = seed,
            BestScore = 100,
            TimeProvider = time,
            RenderOptions = RenderOptions.Default,
            Delay = (delay, token) =>
            {
                token.ThrowIfCancellationRequested();
                time.Advance(delay);
                return Task.CompletedTask;
            },
        };

        return new GameLoop().RunAttemptAsync(engine, renderer, input, options);
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        private long _timestamp;
        private DateTimeOffset _now = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);

        public TimeSpan Elapsed => TimeSpan.FromTicks(_timestamp);

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override DateTimeOffset GetUtcNow() => _now;

        public override long GetTimestamp() => _timestamp;

        public void Advance(TimeSpan delta)
        {
            _timestamp += delta.Ticks;
            _now += delta;
        }
    }

    private sealed class ScriptedInputSource : IInputSource
    {
        private readonly ManualTimeProvider _time;
        private readonly List<(TimeSpan At, ConsoleKeyInfo Key)> _events = [];

        public ScriptedInputSource(ManualTimeProvider time)
        {
            _time = time;
        }

        public CancellationToken Cancellation { get; set; } = CancellationToken.None;

        public CancellationToken CancellationToken => Cancellation;

        public int BeginCount { get; private set; }

        public int EndCount { get; private set; }

        public TimeSpan? ConsumedAt { get; private set; }

        private int _next;

        public void Add(TimeSpan at, ConsoleKey key)
        {
            _events.Add((at, new ConsoleKeyInfo('\0', key, shift: false, alt: false, control: false)));
            _events.Sort((left, right) => left.At.CompareTo(right.At));
        }

        public void Begin() => BeginCount++;

        public void End() => EndCount++;

        public bool TryRead(out ConsoleKeyInfo key)
        {
            key = default;
            if (_next >= _events.Count)
            {
                return false;
            }

            var next = _events[_next];
            if (_time.Elapsed < next.At)
            {
                return false;
            }

            _next++;
            ConsumedAt ??= _time.Elapsed;
            key = next.Key;
            return true;
        }
    }

    private sealed class FakeRenderer : IGameRenderer
    {
        public List<HudModel> Frames { get; } = [];

        public List<TimeSpan> Times { get; } = [];

        public Func<TimeSpan>? Clock { get; set; }

        public int EnterCount { get; private set; }

        public int LeaveCount { get; private set; }

        public bool ThrowOnDraw { get; set; }

        public void Enter() => EnterCount++;

        public void Leave() => LeaveCount++;

        public void DrawText(TextScreen screen)
        {
        }

        public RenderResult Draw(RenderBuffer buffer, HudModel hud)
        {
            if (ThrowOnDraw)
            {
                throw new InvalidOperationException("Testna izjema pri izrisu.");
            }

            Frames.Add(hud);
            if (Clock is not null)
            {
                Times.Add(Clock());
            }

            return RenderResult.Ok;
        }
    }
}
