using System.Collections.Immutable;
using Kaca.Cli;
using Kaca.Cli.App;
using Kaca.Cli.Input;
using Kaca.Cli.Rendering;
using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Progression;
using Kaca.Core.Rendering;
using Kaca.Core.Skins;
using Kaca.Tests.Fakes;

namespace Kaca.Tests.Cli;

public sealed class AppHostTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);
    private static readonly SkinDefinition StartingSkin = SkinCatalog.GetById(SkinCatalog.StartingSkinId);

    [Fact]
    public async Task CelotenTok_OdGlavnegaMeniaDoKoncnegaZakljucka_ShraniNapredek()
    {
        var initial = PlayerProfile.CreateNew(FixedNow);
        var store = new InMemoryProgressStore(initial);
        var renderer = new RecordingRenderer { SaveCounter = () => store.SaveCount };
        var keys = Enumerable.Repeat(ConsoleKey.Enter, 9)
            .Concat([ConsoleKey.Escape, ConsoleKey.Escape])
            .ToArray();
        var input = new ScriptedInput(keys);
        var runner = new FakeSessionRunner();
        var host = new AppHost(
            store,
            input,
            renderer,
            TestOptions(seed: 42),
            runner);

        var exitCode = await host.RunAsync();

        Assert.Equal(0, exitCode);
        Assert.Equal(1, renderer.EnterCount);
        Assert.Equal(1, renderer.LeaveCount);
        Assert.Equal(1, input.BeginCount);
        Assert.Equal(1, input.EndCount);
        Assert.Equal(9, runner.Calls.Count);
        Assert.Equal(Enumerable.Range(1, 9), runner.Calls.Select(call => call.LevelNumber));
        Assert.All(runner.Calls, call =>
        {
            Assert.Equal(42, call.Seed);
            Assert.Equal("skin-zelena", call.SkinId);
            Assert.False(call.AsciiMode);
        });

        Assert.Equal(9, store.SaveCount);
        Assert.Equal(Enumerable.Range(1, 9).ToImmutableHashSet(), store.Profile.CompletedLevels);
        Assert.Equal(Enumerable.Range(1, 9).ToImmutableHashSet(), store.Profile.UnlockedLevels);
        Assert.Equal(SkinCatalog.All.Select(skin => skin.Id).ToImmutableHashSet(), store.Profile.UnlockedSkins);
        Assert.Equal(9, store.Profile.BestScores.Count);
        Assert.All(Enumerable.Range(1, 9), level =>
            Assert.Equal(100 * level, store.Profile.BestScores[level]));

        Assert.Equal("Kača: Kraljevska pot", renderer.Screens[0].Title);

        for (var level = 1; level <= 8; level++)
        {
            var title = $"Stopnja {level} dokončana";
            var index = renderer.Screens.FindIndex(screen => screen.Title == title);
            Assert.True(index >= 0, $"Manjka zaslon {title}.");
            var screen = renderer.Screens[index];
            Assert.Contains($"Rezultat: {100 * level}", screen.Lines);
            var unlockedLine = screen.Lines.Single(line => line.StartsWith("Odklenjeno:", StringComparison.Ordinal));
            Assert.StartsWith("Odklenjeno: ", unlockedLine);
            if (level == 3)
            {
                Assert.Equal("Odklenjeno: Zlata", unlockedLine);
            }
            Assert.Equal(level, renderer.SaveCountsAtDraw[index]);

            if (level == 3)
            {
                Assert.Contains("Predogled: ★●●●●●", screen.Lines);
                Assert.Contains("Naprej: Enter   Ponovni zagon: R   Glavni meni: Esc", screen.Lines);
            }
        }

        var endings = renderer.Screens
            .Select((screen, index) => (screen, index))
            .Where(item => item.screen.Title == "Čestitke, Carska kača!")
            .ToList();
        var ending = Assert.Single(endings);
        Assert.Equal(9, renderer.SaveCountsAtDraw[ending.index]);
        var endingText = string.Join("\n", ending.screen.Lines);
        Assert.Contains("9 stopenj", endingText);
        Assert.Contains("vsi skini", endingText);
        Assert.Contains("✹●●●●●", endingText);
        Assert.Contains("Esc", endingText);
    }

    [Fact]
    public async Task Stopnje_EnterNaZaklenjenoStopnjo_NeZazeneIgre()
    {
        var profile = PlayerProfile.CreateNew(FixedNow) with
        {
            CompletedLevels = ImmutableHashSet.Create(1),
            BestScores = ImmutableDictionary<int, int>.Empty.Add(1, 90),
            UnlockedLevels = ImmutableHashSet.Create(1, 2),
        };
        var store = new InMemoryProgressStore(profile);
        var renderer = new RecordingRenderer();
        var input = new ScriptedInput(
            ConsoleKey.DownArrow,
            ConsoleKey.Enter,
            ConsoleKey.RightArrow,
            ConsoleKey.Enter,
            ConsoleKey.Escape,
            ConsoleKey.Escape);
        var runner = new FakeSessionRunner();
        var host = new AppHost(store, input, renderer, TestOptions(), runner);

        var exitCode = await host.RunAsync();

        Assert.Equal(0, exitCode);
        Assert.Empty(runner.Calls);
        Assert.Equal(0, store.SaveCount);
        var levelScreen = renderer.Screens.Last(screen => screen.Title == "Stopnje");
        Assert.Contains("Dokonči stopnjo 2", levelScreen.Footer);
        Assert.Contains("✓", string.Join("\n", levelScreen.Lines));
        Assert.Contains("Najbolje: 90", string.Join("\n", levelScreen.Lines));
        Assert.Contains("[Z]", string.Join("\n", levelScreen.Lines));
    }

    [Fact]
    public async Task IzbiraZaklenjenegaSkina_NeSpremeniProfilaInNeShrani()
    {
        var store = new InMemoryProgressStore(PlayerProfile.CreateNew(FixedNow));
        var renderer = new RecordingRenderer { SaveCounter = () => store.SaveCount };
        var input = new ScriptedInput(
            ConsoleKey.DownArrow,
            ConsoleKey.DownArrow,
            ConsoleKey.Enter,
            ConsoleKey.DownArrow,
            ConsoleKey.Enter,
            ConsoleKey.Escape,
            ConsoleKey.Escape);
        var runner = new FakeSessionRunner();
        var host = new AppHost(store, input, renderer, TestOptions(), runner);

        var exitCode = await host.RunAsync();

        Assert.Equal(0, exitCode);
        Assert.Empty(runner.Calls);
        Assert.Equal(0, store.SaveCount);
        Assert.Equal("skin-zelena", store.Profile.SelectedSkinId);
        var locked = Assert.Single(renderer.Screens, screen =>
            screen.Title == "Skini" && screen.Footer is not null && screen.Footer.Contains("je zaklenjen", StringComparison.Ordinal));
        Assert.Contains("Odkleni z dokončanjem stopnje 1", locked.Footer);
        var lockedIndex = renderer.Screens.IndexOf(locked);
        Assert.Equal(0, renderer.SaveCountsAtDraw[lockedIndex]);
        var zelenaLine = locked.Lines.Single(line => line.Contains("Zelena", StringComparison.Ordinal));
        Assert.Contains("✓", zelenaLine);
    }

    [Fact]
    public async Task IzbiraOdklenjenegaSkina_TakojShrani()
    {
        var profile = PlayerProfile.CreateNew(FixedNow) with
        {
            UnlockedSkins = ImmutableHashSet.Create("skin-zelena", "skin-bakrena"),
        };
        var store = new InMemoryProgressStore(profile);
        var renderer = new RecordingRenderer { SaveCounter = () => store.SaveCount };
        var input = new ScriptedInput(
            ConsoleKey.DownArrow,
            ConsoleKey.DownArrow,
            ConsoleKey.Enter,
            ConsoleKey.DownArrow,
            ConsoleKey.Enter,
            ConsoleKey.Enter,
            ConsoleKey.Escape,
            ConsoleKey.Escape);
        var host = new AppHost(store, input, renderer, TestOptions(), new FakeSessionRunner());

        var exitCode = await host.RunAsync();

        Assert.Equal(0, exitCode);
        Assert.Equal(1, store.SaveCount);
        Assert.Equal("skin-bakrena", store.Profile.SelectedSkinId);

        // Po izbiri se vrne v glavni meni z obvestilom; shramba je že posodobljena.
        var selected = renderer.Screens.Last(screen =>
            screen.Title == "Kača: Kraljevska pot"
            && screen.Footer is not null
            && screen.Footer.Contains("Izbran skin: Bakrena", StringComparison.Ordinal));
        var selectedIndex = renderer.Screens.IndexOf(selected);
        Assert.Equal(1, renderer.SaveCountsAtDraw[selectedIndex]);
        Assert.Contains(selected.Lines, line => line.StartsWith(">", StringComparison.Ordinal) && line.Contains("Skini", StringComparison.Ordinal));

        // Ob ponovnem odprtju galerije je Bakrena označena kot aktivna.
        var reopened = renderer.Screens.Last(screen => screen.Title == "Skini");
        var bakrenaLine = reopened.Lines.Single(line => line.Contains("Bakrena", StringComparison.Ordinal));
        Assert.Contains("✓", bakrenaLine);
        Assert.DoesNotContain("Odkleni", bakrenaLine);
        var zelenaLine = reopened.Lines.Single(line => line.Contains("Zelena", StringComparison.Ordinal));
        Assert.DoesNotContain("✓", zelenaLine);
    }

    [Fact]
    public async Task Ponastavitev_PreklicNespremeni_PotrditevShraniInTakojPosodobiMenije()
    {
        var progressed = PlayerProfile.CreateNew(FixedNow) with
        {
            CompletedLevels = ImmutableHashSet.Create(1, 2),
            BestScores = ImmutableDictionary<int, int>.Empty.Add(1, 90).Add(2, 120),
            UnlockedLevels = ImmutableHashSet.Create(1, 2, 3),
            UnlockedSkins = ImmutableHashSet.Create("skin-zelena", "skin-bakrena", "skin-srebrna"),
            SelectedSkinId = "skin-bakrena",
        };
        var store = new InMemoryProgressStore(progressed);
        var renderer = new RecordingRenderer { SaveCounter = () => store.SaveCount };
        var keys = new[]
        {
            ConsoleKey.DownArrow,
            ConsoleKey.DownArrow,
            ConsoleKey.DownArrow,
            ConsoleKey.DownArrow,
            ConsoleKey.Enter, // odpri potrditev
            ConsoleKey.Escape, // prekliči
            ConsoleKey.Enter, // ponovno odpri
            ConsoleKey.Enter, // potrdi ponastavitev
            ConsoleKey.DownArrow,
            ConsoleKey.Enter, // Stopnje
            ConsoleKey.Escape,
            ConsoleKey.DownArrow,
            ConsoleKey.Enter, // Skini
            ConsoleKey.Escape,
            ConsoleKey.Escape,
        };
        var input = new ScriptedInput(keys);
        var host = new AppHost(store, input, renderer, TestOptions(), new FakeSessionRunner());

        var exitCode = await host.RunAsync();

        Assert.Equal(0, exitCode);
        Assert.Equal(1, store.SaveCount);
        Assert.Empty(store.Profile.CompletedLevels);
        Assert.Empty(store.Profile.BestScores);
        Assert.Equal(ImmutableHashSet.Create(1), store.Profile.UnlockedLevels);
        Assert.Equal(ImmutableHashSet.Create("skin-zelena"), store.Profile.UnlockedSkins);
        Assert.Equal("skin-zelena", store.Profile.SelectedSkinId);

        var resetNotice = Assert.Single(renderer.Screens, screen =>
            screen.Title == "Kača: Kraljevska pot"
            && screen.Footer is not null
            && screen.Footer.Contains("Napredek je ponastavljen.", StringComparison.Ordinal));
        var resetIndex = renderer.Screens.IndexOf(resetNotice);
        Assert.Equal(1, renderer.SaveCountsAtDraw[resetIndex]);
        var earlierScreens = renderer.Screens.Take(resetIndex).ToList();
        Assert.All(earlierScreens, screen =>
        {
            var index = renderer.Screens.IndexOf(screen);
            Assert.Equal(0, renderer.SaveCountsAtDraw[index]);
        });

        var levelScreen = renderer.Screens.Last(screen => screen.Title == "Stopnje");
        var levelText = string.Join("\n", levelScreen.Lines);
        Assert.Contains("[ ] 1. stopnja", levelText);
        Assert.DoesNotContain("✓", levelText);
        Assert.Contains("[Z] 2. stopnja", levelText);
        Assert.DoesNotContain("Najbolje:", levelText);

        var skinScreen = renderer.Screens.Last(screen => screen.Title == "Skini");
        var zelenaLine = skinScreen.Lines.Single(line => line.Contains("Zelena", StringComparison.Ordinal));
        Assert.Contains("✓", zelenaLine);
        var bakrenaLine = skinScreen.Lines.Single(line => line.Contains("Bakrena", StringComparison.Ordinal));
        Assert.Contains("⚿", bakrenaLine);
        Assert.Contains("Odkleni z dokončanjem stopnje 1", bakrenaLine);
        Assert.DoesNotContain(skinScreen.Lines.Where(line => !line.Contains("Zelena", StringComparison.Ordinal)), line => line.Contains("✓", StringComparison.Ordinal));
    }

    [Fact]
    public async Task IzhodIzIgre_VrneVMeni()
    {
        var store = new InMemoryProgressStore(PlayerProfile.CreateNew(FixedNow));
        var renderer = new RecordingRenderer();
        var input = new ScriptedInput(ConsoleKey.Enter, ConsoleKey.Escape, ConsoleKey.Escape);
        var runner = new FakeSessionRunner();
        runner.Enqueue((engine, _) => new AttemptResult(AttemptOutcome.Back, engine.Snapshot, 1, 1));
        var host = new AppHost(store, input, renderer, TestOptions(), runner);

        var exitCode = await host.RunAsync();

        Assert.Equal(0, exitCode);
        var call = Assert.Single(runner.Calls);
        Assert.Equal(1, call.LevelNumber);
        Assert.Equal(0, store.SaveCount);
        Assert.Equal(2, renderer.Screens.Count(screen => screen.Title == "Kača: Kraljevska pot"));
        Assert.Equal(1, renderer.EnterCount);
        Assert.Equal(1, renderer.LeaveCount);
        Assert.Equal(1, input.BeginCount);
        Assert.Equal(1, input.EndCount);
    }

    [Fact]
    public async Task PonovniZagonNaZaslonuZakljucka_ZazeneIstoStopnjo()
    {
        var store = new InMemoryProgressStore(PlayerProfile.CreateNew(FixedNow));
        var renderer = new RecordingRenderer { SaveCounter = () => store.SaveCount };
        var input = new ScriptedInput(
            ConsoleKey.Enter,
            ConsoleKey.R,
            ConsoleKey.Escape,
            ConsoleKey.Escape);
        var runner = new FakeSessionRunner { DefaultBehavior = FakeSessionRunner.AutoComplete(_ => 55) };
        var host = new AppHost(store, input, renderer, TestOptions(seed: 7), runner);

        var exitCode = await host.RunAsync();

        Assert.Equal(0, exitCode);
        Assert.Equal(2, runner.Calls.Count);
        Assert.All(runner.Calls, call =>
        {
            Assert.Equal(1, call.LevelNumber);
            Assert.Equal(7, call.Seed);
        });
        Assert.Equal(2, store.SaveCount);
        var completions = renderer.Screens.Where(screen => screen.Title == "Stopnja 1 dokončana").ToList();
        Assert.Equal(2, completions.Count);
        Assert.Contains("Odklenjeno: Bakrena", completions[0].Lines);
        Assert.DoesNotContain(completions[1].Lines, line => line.StartsWith("Odklenjeno:", StringComparison.Ordinal));
        Assert.Contains("Najboljši rezultat: 55", completions[1].Lines);
    }

    [Fact]
    public async Task NapakaShranjevanja_PrikazeOpozoriloInNadaljuje()
    {
        var store = new InMemoryProgressStore(PlayerProfile.CreateNew(FixedNow)) { FailSaves = true };
        var renderer = new RecordingRenderer();
        var input = new ScriptedInput(ConsoleKey.Enter, ConsoleKey.Escape, ConsoleKey.Escape);
        var host = new AppHost(store, input, renderer, TestOptions(), new FakeSessionRunner());

        var exitCode = await host.RunAsync();

        Assert.Equal(0, exitCode);
        Assert.Equal(0, store.SaveCount);
        var completion = Assert.Single(renderer.Screens, screen => screen.Title == "Stopnja 1 dokončana");
        Assert.NotNull(completion.Footer);
        Assert.Contains("Opozorilo: napredka ni bilo mogoče shraniti", completion.Footer);
        Assert.Contains("Rezultat: 100", completion.Lines);
    }

    [Fact]
    public async Task PokvarjenProfil_OpzoriloVGlavnemMeniju()
    {
        var store = new InMemoryProgressStore(PlayerProfile.CreateNew(FixedNow))
        {
            CorruptionRecoveredOnLoad = true,
            CorruptBackupPathOnLoad = "/tmp/kaca/profile.corrupt-20261229T120000Z.json",
        };
        var renderer = new RecordingRenderer();
        var input = new ScriptedInput(ConsoleKey.Escape);
        var host = new AppHost(store, input, renderer, TestOptions(), new FakeSessionRunner());

        var exitCode = await host.RunAsync();

        Assert.Equal(0, exitCode);
        var main = renderer.Screens[0];
        Assert.Equal("Kača: Kraljevska pot", main.Title);
        Assert.NotNull(main.Footer);
        Assert.Contains(MenuController.CorruptProfileNotice, main.Footer);
        Assert.Contains("profile.corrupt-20261229T120000Z.json", main.Footer);
        Assert.Equal(0, store.SaveCount);
    }

    [Fact]
    public async Task AppHost_UporabiSemeInAsciiIzNastavitev()
    {
        var store = new InMemoryProgressStore(PlayerProfile.CreateNew(FixedNow));
        var renderer = new RecordingRenderer();
        var input = new ScriptedInput(ConsoleKey.Enter, ConsoleKey.Escape, ConsoleKey.Escape);
        var runner = new FakeSessionRunner();
        var host = new AppHost(
            store,
            input,
            renderer,
            TestOptions(seed: 42, ascii: true),
            runner);

        var exitCode = await host.RunAsync();

        Assert.Equal(0, exitCode);
        var call = Assert.Single(runner.Calls);
        Assert.Equal(42, call.Seed);
        Assert.True(call.AsciiMode);
        Assert.Equal("skin-zelena", call.SkinId);
    }

    [Fact]
    public void Program_RazcleniArgumente()
    {
        var parsed = Program.ParseArguments(["--ascii", "--seed", "42"], _ => null);
        Assert.Equal(0, parsed.ExitCode);
        Assert.NotNull(parsed.Options);
        Assert.True(parsed.Options.Ascii);
        Assert.Equal(42, parsed.Options.Seed);
        Assert.False(parsed.IsHelp);

        var byEquals = Program.ParseArguments(["--seed=7"], _ => null);
        Assert.Equal(7, byEquals.Options!.Seed);
        Assert.False(byEquals.Options.Ascii);

        var fromEnv = Program.ParseArguments([], name => name == "KACA_ASCII" ? "1" : null);
        Assert.Equal(0, fromEnv.ExitCode);
        Assert.True(fromEnv.Options!.Ascii);
        Assert.Null(fromEnv.Options.Seed);

        var defaults = Program.ParseArguments([], _ => null);
        Assert.Equal(0, defaults.ExitCode);
        Assert.False(defaults.Options!.Ascii);
        Assert.Null(defaults.Options.Seed);
    }

    [Fact]
    public void Program_PomocInNapacniArgumenti()
    {
        var help = Program.ParseArguments(["--help"], _ => null);
        Assert.True(help.IsHelp);
        Assert.Equal(0, help.ExitCode);
        Assert.NotNull(help.Output);
        Assert.Contains("Uporaba:", help.Output);
        Assert.Contains("--ascii", help.Output);
        Assert.Contains("--seed", help.Output);
        Assert.Contains("--help", help.Output);

        var unknown = Program.ParseArguments(["--neznan"], _ => null);
        Assert.False(unknown.IsHelp);
        Assert.Equal(2, unknown.ExitCode);
        Assert.Null(unknown.Options);
        Assert.Contains("Neznan argument: --neznan", unknown.Error);

        var missingSeed = Program.ParseArguments(["--seed"], _ => null);
        Assert.Equal(2, missingSeed.ExitCode);
        Assert.Null(missingSeed.Options);

        var badSeed = Program.ParseArguments(["--seed", "abc"], _ => null);
        Assert.Equal(2, badSeed.ExitCode);
        Assert.Null(badSeed.Options);
    }

    [Fact]
    public void GameOverZaslon_PrikazeVzrokJabolkaTockeInNajboljse()
    {
        var definition = LevelCatalog.Get(5);
        var layout = LevelBuilder.Build(definition);
        var engine = new GameEngine(definition, layout, new Kaca.Core.Random.SeededRandomSource(1));
        engine.Reset(new GameState
        {
            Definition = definition,
            Layout = layout,
            Phase = GamePhase.GameOver,
            DeathCause = DeathCause.Rock,
        });
        var snapshot = engine.Snapshot;
        var buffer = RenderBuffer.FromSnapshot(snapshot, StartingSkin, RenderOptions.Default);
        var hud = HudModel.FromSnapshot(snapshot, StartingSkin, bestScore: 320);
        var caps = new ConsoleCapabilities
        {
            ColorDepth = ColorDepth.None,
            AsciiMode = false,
            IsOutputRedirected = true,
            UseAnsi = false,
            Width = 120,
            Height = 40,
        };
        var renderer = new AnsiRenderer(new StringWriter(), caps);

        var frame = renderer.RenderFrame(buffer, hud);

        Assert.Contains("Stopnja 5/9", frame);
        Assert.Contains("KONEC IGRE", frame);
        Assert.Contains("Vzrok: trk v skalo", frame);
        Assert.Contains($"Jabolka: 0/{definition.ApplesToWin}", frame);
        Assert.Contains("Točke: 0", frame);
        Assert.Contains("Najbolje: 320", frame);
        Assert.Contains("R: ponovni zagon", frame);
        Assert.Contains("Esc: meni", frame);
    }

    private static AppHostOptions TestOptions(int? seed = null, bool ascii = false)
    {
        return new AppHostOptions
        {
            Seed = seed,
            AsciiMode = ascii,
            TimeProvider = new FakeTimeProvider(FixedNow),
            PollDelay = _ => throw new InvalidOperationException("Testni vhod je prazen."),
        };
    }

    private sealed class ScriptedInput : IInputSource
    {
        private readonly Queue<ConsoleKey> _keys;

        public ScriptedInput(params ConsoleKey[] keys)
        {
            _keys = new Queue<ConsoleKey>(keys);
        }

        public CancellationToken CancellationToken => CancellationToken.None;

        public int BeginCount { get; private set; }

        public int EndCount { get; private set; }

        public void Begin() => BeginCount++;

        public void End() => EndCount++;

        public bool TryRead(out ConsoleKeyInfo key)
        {
            if (_keys.Count == 0)
            {
                key = default;
                return false;
            }

            key = new ConsoleKeyInfo('\0', _keys.Dequeue(), shift: false, alt: false, control: false);
            return true;
        }
    }

    private sealed class RecordingRenderer : IGameRenderer
    {
        public List<TextScreen> Screens { get; } = [];

        public List<int> SaveCountsAtDraw { get; } = [];

        public Func<int>? SaveCounter { get; set; }

        public int EnterCount { get; private set; }

        public int LeaveCount { get; private set; }

        public void Enter() => EnterCount++;

        public void Leave() => LeaveCount++;

        public RenderResult Draw(RenderBuffer buffer, HudModel hud) => RenderResult.Ok;

        public void DrawText(TextScreen screen)
        {
            Screens.Add(screen);
            SaveCountsAtDraw.Add(SaveCounter?.Invoke() ?? 0);
        }
    }

    private sealed record SessionCall(
        int LevelNumber,
        int Seed,
        string SkinId,
        int? BestScore,
        bool AsciiMode);

    private sealed class FakeSessionRunner : IGameSessionRunner
    {
        private readonly Queue<Func<GameEngine, GameLoopOptions, AttemptResult>> _script = new();

        public List<SessionCall> Calls { get; } = [];

        public Func<GameEngine, GameLoopOptions, AttemptResult> DefaultBehavior { get; set; } = AutoComplete();

        public void Enqueue(Func<GameEngine, GameLoopOptions, AttemptResult> behavior)
        {
            _script.Enqueue(behavior);
        }

        public static Func<GameEngine, GameLoopOptions, AttemptResult> AutoComplete(Func<int, int>? score = null)
        {
            return (engine, _) =>
            {
                var snapshot = engine.Snapshot;
                var points = score?.Invoke(snapshot.LevelNumber) ?? 100 * snapshot.LevelNumber;
                var completed = snapshot with
                {
                    Phase = GamePhase.LevelCompleted,
                    Score = points,
                    ApplesEaten = snapshot.ApplesToWin,
                };
                return new AttemptResult(AttemptOutcome.LevelCompleted, completed, 1, 1);
            };
        }

        public Task<AttemptResult> RunAsync(
            GameEngine engine,
            IGameRenderer renderer,
            IInputSource input,
            GameLoopOptions options,
            CancellationToken cancellationToken)
        {
            var snapshot = engine.Snapshot;
            Calls.Add(new SessionCall(
                snapshot.LevelNumber,
                options.Seed,
                options.Skin.Id,
                options.BestScore,
                options.RenderOptions.AsciiMode));
            var behavior = _script.Count > 0 ? _script.Dequeue() : DefaultBehavior;
            return Task.FromResult(behavior(engine, options));
        }
    }
}
