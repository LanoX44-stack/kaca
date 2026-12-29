using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Mechanics;
using Kaca.Core.Random;

namespace Kaca.Tests;

public sealed class FireVentsTests
{
    private static LevelDefinition VentLevel(
        int width = 12,
        int height = 12,
        int applesToWin = 5,
        EdgeBehavior edge = EdgeBehavior.Solid)
    {
        return TestLevels.Definition(
            number: 7,
            width: width,
            height: height,
            applesToWin: applesToWin,
            edge: edge,
            mechanics: new MechanicSet(RockCount: 0, FireVentCount: 1));
    }

    [Fact]
    public void Faze_13_14_18_19_21_22_23_24()
    {
        Assert.Equal(FireVentPhase.Calm, FireVents.Phase(0));
        Assert.Equal(FireVentPhase.Calm, FireVents.Phase(13));
        Assert.Equal(FireVentPhase.Warning, FireVents.Phase(14));
        Assert.Equal(FireVentPhase.Warning, FireVents.Phase(18));
        Assert.Equal(FireVentPhase.Eruption, FireVents.Phase(19));
        Assert.Equal(FireVentPhase.Eruption, FireVents.Phase(20));
        Assert.Equal(FireVentPhase.Eruption, FireVents.Phase(21));
        Assert.Equal(FireVentPhase.Cooling, FireVents.Phase(22));
        Assert.Equal(FireVentPhase.Cooling, FireVents.Phase(23));
        Assert.Equal(FireVentPhase.Calm, FireVents.Phase(24));
        Assert.Equal(FireVentPhase.Calm, FireVents.Phase(48));
        Assert.Equal(FireVentPhase.Cooling, FireVents.Phase(47));
    }

    [Theory]
    [InlineData(13, 6)]
    [InlineData(14, 5)]
    [InlineData(18, 1)]
    [InlineData(19, 0)]
    [InlineData(20, 0)]
    [InlineData(21, 0)]
    [InlineData(22, 21)]
    [InlineData(23, 20)]
    [InlineData(0, 19)]
    [InlineData(24, 19)]
    public void TicksUntilEruption_JePravilen(int tick, int expected)
    {
        Assert.Equal(expected, FireVents.TicksUntilEruption(tick));
    }

    [Theory]
    [InlineData(0, true, "v")]
    [InlineData(0, false, "·")]
    [InlineData(13, true, "v")]
    [InlineData(14, true, "!")]
    [InlineData(18, false, "!")]
    [InlineData(19, true, "^")]
    [InlineData(19, false, "▲")]
    [InlineData(21, true, "^")]
    [InlineData(22, true, "v")]
    [InlineData(22, false, "·")]
    [InlineData(23, true, "v")]
    public void DisplayGlyph_UstrezaFazi(int tick, bool ascii, string expected)
    {
        Assert.Equal(expected, FireVents.DisplayGlyph(tick, ascii));
    }

    [Fact]
    public void IsLethal_SamoMedIzbruhom()
    {
        for (var tick = 0; tick < 48; tick++)
        {
            var phase = FireVents.NormalizeTick(tick);
            var expected = phase is 19 or 20 or 21;
            Assert.Equal(expected, FireVents.IsLethal(tick));
        }
    }

    [Fact]
    public void AnyVentOccupied_PreveriGlavoInTelo()
    {
        var layout = TestLevels.BuildLayout(vents: [new Position(5, 5)]);
        var headOnVent = new[] { new Position(5, 5), new Position(4, 5), new Position(3, 5) };
        var bodyOnVent = new[] { new Position(6, 5), new Position(5, 5), new Position(4, 5) };
        var offVent = new[] { new Position(6, 6), new Position(5, 6), new Position(4, 6) };

        Assert.False(FireVents.AnyVentOccupied(layout, headOnVent, 13));
        Assert.False(FireVents.AnyVentOccupied(layout, headOnVent, 14));
        Assert.False(FireVents.AnyVentOccupied(layout, headOnVent, 18));
        Assert.True(FireVents.AnyVentOccupied(layout, headOnVent, 19));
        Assert.True(FireVents.AnyVentOccupied(layout, headOnVent, 20));
        Assert.True(FireVents.AnyVentOccupied(layout, headOnVent, 21));
        Assert.False(FireVents.AnyVentOccupied(layout, headOnVent, 22));
        Assert.True(FireVents.AnyVentOccupied(layout, bodyOnVent, 20));
        Assert.False(FireVents.AnyVentOccupied(layout, offVent, 20));
    }

    [Fact]
    public void Engine_SmrtNaTelesuObIzbruhu()
    {
        var definition = VentLevel();
        Position[] snake = [new Position(5, 5), new Position(5, 6), new Position(5, 7)];
        var layout = TestLevels.BuildLayout(startSnake: snake, vents: [new Position(5, 6)]);
        var state = TestLevels.State(definition, layout, apple: new Position(10, 10), snake: snake, tick: 18);
        var engine = new GameEngine(definition, layout, new SeededRandomSource(1));
        engine.Reset(state);

        var result = engine.Step(GameInput.None);

        Assert.Equal(19, result.Snapshot.Tick);
        Assert.Equal(GamePhase.GameOver, result.Snapshot.Phase);
        Assert.Equal(DeathCause.FireVent, result.Snapshot.DeathCause);
        Assert.Equal(new Position(6, 5), result.Snapshot.Head);
        var died = Assert.Single(result.Events.OfType<SnakeDied>());
        Assert.Equal(DeathCause.FireVent, died.Cause);
    }

    [Theory]
    [InlineData(13)]
    [InlineData(14)]
    [InlineData(18)]
    [InlineData(22)]
    public void Engine_VarenTick_NaOdprtiniNeUmre(int tick)
    {
        var definition = VentLevel();
        Position[] snake = [new Position(5, 5), new Position(4, 5), new Position(3, 5)];
        var layout = TestLevels.BuildLayout(startSnake: snake, vents: [new Position(6, 5)]);
        var state = TestLevels.State(definition, layout, apple: new Position(10, 10), snake: snake, tick: tick - 1);
        var engine = new GameEngine(definition, layout, new SeededRandomSource(1));
        engine.Reset(state);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.Playing, result.Snapshot.Phase);
        Assert.Equal(new Position(6, 5), result.Snapshot.Head);
    }

    [Theory]
    [InlineData(19)]
    [InlineData(20)]
    [InlineData(21)]
    public void Engine_IzbruhNaGlaviOdprtine_Umre(int tick)
    {
        var definition = VentLevel();
        Position[] snake = [new Position(5, 5), new Position(4, 5), new Position(3, 5)];
        var layout = TestLevels.BuildLayout(startSnake: snake, vents: [new Position(6, 5)]);
        var state = TestLevels.State(definition, layout, apple: new Position(10, 10), snake: snake, tick: tick - 1);
        var engine = new GameEngine(definition, layout, new SeededRandomSource(1));
        engine.Reset(state);

        var result = engine.Step(GameInput.None);

        Assert.Equal(GamePhase.GameOver, result.Snapshot.Phase);
        Assert.Equal(DeathCause.FireVent, result.Snapshot.DeathCause);
        Assert.Equal(new Position(6, 5), result.Snapshot.Head);
    }

    [Fact]
    public void Engine_OdprtinaZapuscenPredIzbruhom_JeVarna()
    {
        var definition = VentLevel(edge: EdgeBehavior.Wrap);
        Position[] snake = [new Position(5, 5), new Position(4, 5), new Position(3, 5)];
        var layout = TestLevels.BuildLayout(startSnake: snake, vents: [new Position(6, 5)]);
        var state = TestLevels.State(definition, layout, apple: new Position(10, 10), snake: snake, tick: 12, direction: Direction.Down);
        var engine = new GameEngine(definition, layout, new SeededRandomSource(1));
        engine.Reset(state);

        for (var i = 0; i < 10; i++)
        {
            var result = engine.Step(i == 0 ? GameInput.TurnTo(Direction.Right) : GameInput.None);
            Assert.Equal(GamePhase.Playing, result.Snapshot.Phase);
        }

        Assert.Equal(22, engine.Snapshot.Tick);
    }

    [Fact]
    public void Engine_BrezOdpiranja_NeUmre()
    {
        var definition = TestLevels.Definition(number: 1, edge: EdgeBehavior.Wrap);
        var snake = new[] { new Position(5, 5), new Position(4, 5), new Position(3, 5) };
        var layout = TestLevels.BuildLayout(startSnake: snake);
        var state = TestLevels.State(definition, layout, apple: new Position(8, 8), snake: snake, tick: 18);
        var engine = new GameEngine(definition, layout, new SeededRandomSource(1));
        engine.Reset(state);

        var result = engine.Step(GameInput.None);

        Assert.Equal(19, result.Snapshot.Tick);
        Assert.Equal(GamePhase.Playing, result.Snapshot.Phase);
    }
}
