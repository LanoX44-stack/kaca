using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Random;

namespace Kaca.Tests;

public sealed class DeterminismTests
{
    private const int Seed = 20261229;
    private const int Steps = 500;

    [Fact]
    public void Stopnja9_IstiScenarijInSeme_TrijeTekiSoEnaki()
    {
        var first = RunScenario();
        var second = RunScenario();
        var third = RunScenario();

        // Scenarij vedno izvede natanko 500 korakov (tudi po morebitni smrti so nadaljnji
        // koraki brez učinka); pomembna je enakost končnega posnetka in dnevnika dogodkov.
        Assert.Equal(Steps, first.StepsExecuted);
        Assert.Equal(Steps, second.StepsExecuted);
        Assert.Equal(Steps, third.StepsExecuted);
        Assert.InRange(first.Snapshot.Tick, 1, Steps);
        Assert.NotEmpty(first.Events);

        Assert.Equal(first.Snapshot, second.Snapshot);
        Assert.Equal(first.Snapshot, third.Snapshot);
        Assert.Equal(first.Events, second.Events);
        Assert.Equal(first.Events, third.Events);
    }

    [Fact]
    public void Stopnja9_Scenarij_JeNeodvisenOdSkupnegaStanja()
    {
        // Vmesni tek z drugim semenom ne sme vplivati na naslednji enak tek.
        var baseline = RunScenario();
        _ = RunScenario(seed: 7);
        var repeated = RunScenario();

        Assert.Equal(baseline.Snapshot, repeated.Snapshot);
        Assert.Equal(baseline.Events, repeated.Events);
    }

    [Fact]
    public void Stopnja9_RazlicnoSeme_SpremeniPotek()
    {
        var first = RunScenario();
        var different = RunScenario(seed: Seed + 1);

        Assert.NotEqual(first.Snapshot, different.Snapshot);
    }

    private static (GameSnapshot Snapshot, IReadOnlyList<GameEvent> Events, int StepsExecuted) RunScenario(int seed = Seed)
    {
        var definition = LevelCatalog.Get(9);
        var layout = LevelBuilder.Build(definition);
        var engine = new GameEngine(definition, layout, new SeededRandomSource(seed));
        var events = new List<GameEvent>();

        for (var step = 1; step <= Steps; step++)
        {
            var result = engine.Step(InputFor(step));
            events.AddRange(result.Events);
        }

        return (engine.Snapshot, events, Steps);
    }

    // Kroženje po 2×2 poljih znotraj začetnega območja: vsak korak zavijemo v smeri urinega
    // kazalca, da scenarij ostane determinističen in vključuje premikanje ter hrano na stopnji 9.
    private static GameInput InputFor(int step)
    {
        var turn = (step % 4) switch
        {
            1 => Direction.Down,
            2 => Direction.Left,
            3 => Direction.Up,
            _ => Direction.Right,
        };
        return GameInput.TurnTo(turn);
    }
}
