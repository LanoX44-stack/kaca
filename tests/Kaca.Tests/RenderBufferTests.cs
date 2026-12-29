using System.Collections.Immutable;
using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Rendering;
using Kaca.Core.Skins;

namespace Kaca.Tests;

internal static class RenderTestData
{
    public static GameSnapshot Snapshot(
        LevelDefinition definition,
        LevelLayout layout,
        Position[] snake,
        Position? apple = null,
        GuardState[]? guards = null,
        DragonState? dragon = null,
        Position[]? seenStatic = null,
        int tick = 0,
        GamePhase phase = GamePhase.Playing)
    {
        return new GameSnapshot
        {
            Tick = tick,
            Definition = definition,
            Phase = phase,
            Snake = snake.ToImmutableArray(),
            Apple = apple,
            ApplesEaten = 0,
            Score = 0,
            Guards = (guards ?? []).ToImmutableArray(),
            Dragon = dragon ?? DragonState.Empty,
            Layout = layout,
            SeenStatic = (seenStatic ?? []).ToImmutableHashSet(),
        };
    }

    public static RenderBuffer Render(
        LevelDefinition definition,
        LevelLayout layout,
        Position[] snake,
        SkinDefinition? skin = null,
        Position? apple = null,
        GuardState[]? guards = null,
        DragonState? dragon = null,
        Position[]? seenStatic = null,
        int tick = 0,
        bool ascii = false,
        TrailSparkle[]? sparkles = null)
    {
        var snapshot = Snapshot(definition, layout, snake, apple, guards, dragon, seenStatic, tick);
        return RenderBuffer.FromSnapshot(
            snapshot,
            skin ?? SkinCatalog.All[0],
            new RenderOptions(ascii),
            sparkles);
    }
}

public sealed class RenderBufferTests
{
    private static readonly LevelDefinition PlainLevel = TestLevels.Definition(width: 12, height: 8);
    private static readonly Position[] DefaultSnake = [new(8, 4), new(7, 4), new(6, 4)];

    [Fact]
    public void Buffer_ImaNatankoWxHCelic()
    {
        var layout = TestLevels.BuildLayout(
            startSnake: DefaultSnake,
            rocks: [new Position(1, 1)],
            ice: [new Position(2, 2)],
            vents: [new Position(3, 3)],
            portals: [new PortalPair('A', new Position(4, 4), new Position(5, 5))]);

        var buffer = RenderTestData.Render(
            PlainLevel,
            layout,
            DefaultSnake,
            apple: new Position(9, 1),
            guards: [new GuardState(0, new Position(2, 5))],
            dragon: new DragonState([new Position(10, 6), new Position(11, 6), new Position(1, 7), new Position(0, 7)], Direction.Left));

        Assert.Equal(12, buffer.Width);
        Assert.Equal(8, buffer.Height);
        Assert.Equal(96, buffer.Cells.Length);
        Assert.All(buffer.Cells, cell =>
        {
            Assert.NotNull(cell.Glyph);
            Assert.False(string.IsNullOrEmpty(cell.Foreground));
            Assert.True(Enum.IsDefined(cell.Visibility));
        });
        Assert.Equal(buffer.Cells.Length, buffer.Width * buffer.Height);
        Assert.Equal(buffer[4, 4], buffer.Cells[4 * 12 + 4]);
    }

    [Fact]
    public void Prioriteta_JeNatankoPoNormativnemVrstnemRedu()
    {
        // Vsaka celica preveri en presek dveh plasti; jabolko je samo eno, zato dva buffra.
        var multiple = new LevelDefinition(
            PlainLevel.Number,
            PlainLevel.Id,
            PlainLevel.Name,
            PlainLevel.Width,
            PlainLevel.Height,
            PlainLevel.SpeedHz,
            PlainLevel.ApplesToWin,
            PlainLevel.Edge,
            PlainLevel.Mechanics,
            PlainLevel.LayoutSeed);
        var layout = TestLevels.BuildLayout(
            startSnake: [new Position(8, 1), new Position(9, 1), new Position(10, 1)],
            rocks: [new Position(1, 1)],
            ice: [new Position(1, 1), new Position(2, 1)],
            vents: [new Position(2, 1), new Position(3, 1)],
            portals:
            [
                new PortalPair('A', new Position(3, 1), new Position(11, 1)),
                new PortalPair('B', new Position(4, 1), new Position(0, 6)),
            ]);
        var dragon = new DragonState(
            [new Position(6, 1), new Position(5, 1), new Position(0, 0), new Position(0, 7)],
            Direction.Left);
        var guards = new[]
        {
            new GuardState(0, new Position(4, 1)),
            new GuardState(1, new Position(5, 1)),
        };

        var buffer = RenderTestData.Render(
            multiple,
            layout,
            [new Position(8, 1), new Position(8, 1), new Position(10, 1)],
            skin: SkinCatalog.GetById("skin-zlata"),
            apple: new Position(6, 1),
            guards: guards,
            dragon: dragon,
            tick: 0);

        // skala < led
        Assert.Equal("❄", buffer[1, 1].Glyph);
        // led < odprtina
        Assert.Equal("·", buffer[2, 1].Glyph);
        // odprtina < portal
        Assert.Equal("◈", buffer[3, 1].Glyph);
        Assert.Equal(RenderBuffer.PortalAColor, buffer[3, 1].Foreground);
        // portal < stražar
        Assert.Equal("◆", buffer[4, 1].Glyph);
        // stražar < Zmajevo telo
        Assert.Equal("d", buffer[5, 1].Glyph);
        // Zmaj < jabolko
        Assert.Equal("*", buffer[6, 1].Glyph);
        // glava < telo: na istem polju zmaga glava.
        Assert.Equal("★", buffer[8, 1].Glyph);

        // jabolko < telo kače
        var bodyOverApple = RenderTestData.Render(
            multiple,
            layout,
            [new Position(8, 1), new Position(7, 1), new Position(10, 1)],
            apple: new Position(7, 1));
        Assert.Equal("○", bodyOverApple[7, 1].Glyph);

        // glava < telo: tudi če bi bili na istem polju, zmaga glava.
        var headOverBody = RenderTestData.Render(
            multiple,
            layout,
            [new Position(8, 1), new Position(8, 1), new Position(10, 1)],
            skin: SkinCatalog.GetById("skin-zlata"));
        Assert.Equal("★", headOverBody[8, 1].Glyph);
    }

    [Fact]
    public void Vsebine_UporabijoPraveGlipeInBarve()
    {
        var definition = TestLevels.Definition(width: 20, height: 12);
        var snake = new[] { new Position(10, 6), new Position(9, 6), new Position(8, 6) };
        var layout = TestLevels.BuildLayout(
            startSnake: snake,
            rocks: [new Position(2, 2)],
            portals:
            [
                new PortalPair('A', new Position(3, 3), new Position(4, 4)),
                new PortalPair('B', new Position(5, 5), new Position(6, 6)),
            ],
            vents: [new Position(7, 7)],
            ice: [new Position(17, 7)]);
        var dragon = new DragonState(
            [new Position(12, 7), new Position(13, 7), new Position(14, 7), new Position(15, 7)],
            Direction.Left);
        var guards = new[] { new GuardState(0, new Position(11, 7)) };

        var buffer = RenderTestData.Render(
            definition,
            layout,
            snake,
            skin: SkinCatalog.GetById("skin-zlata"),
            apple: new Position(16, 7),
            guards: guards,
            dragon: dragon,
            tick: 14);

        Assert.Equal("★", buffer[10, 6].Glyph);
        Assert.Equal("●", buffer[9, 6].Glyph);
        Assert.Equal("*", buffer[16, 7].Glyph);
        Assert.Equal("#", buffer[2, 2].Glyph);
        Assert.Equal("◈", buffer[3, 3].Glyph);
        Assert.Equal("◈", buffer[4, 4].Glyph);
        Assert.Equal(RenderBuffer.PortalAColor, buffer[3, 3].Foreground);
        Assert.Equal(buffer[3, 3].Foreground, buffer[4, 4].Foreground);
        Assert.Equal("◈", buffer[5, 5].Glyph);
        Assert.Equal("◈", buffer[6, 6].Glyph);
        Assert.Equal(RenderBuffer.PortalBColor, buffer[5, 5].Foreground);
        Assert.NotEqual(buffer[3, 3].Foreground, buffer[5, 5].Foreground);
        Assert.Equal("!", buffer[7, 7].Glyph);
        Assert.Equal("❄", buffer[17, 7].Glyph);
        Assert.Equal("D", buffer[12, 7].Glyph);
        Assert.Equal("d", buffer[13, 7].Glyph);
        Assert.Equal("◆", buffer[11, 7].Glyph);
    }

    [Theory]
    [InlineData(0, "·")]
    [InlineData(14, "!")]
    [InlineData(19, "▲")]
    [InlineData(22, "·")]
    public void Odprtina_SpreminjaGlifGledeNaFazo(int tick, string expectedGlyph)
    {
        var definition = TestLevels.Definition(width: 10, height: 10);
        var snake = new[] { new Position(5, 5), new Position(4, 5), new Position(3, 5) };
        var layout = TestLevels.BuildLayout(startSnake: snake, vents: [new Position(7, 7)]);

        var buffer = RenderTestData.Render(definition, layout, snake, tick: tick);

        Assert.Equal(expectedGlyph, buffer[7, 7].Glyph);
    }

    [Fact]
    public void Megla_SpoštujeVidnostInNeRazkrijeDinamike()
    {
        var definition = TestLevels.Definition(
            number: 5,
            width: 20,
            height: 20,
            mechanics: new MechanicSet(Fog: true));
        var snake = new[] { new Position(3, 3), new Position(2, 3), new Position(1, 3) };
        var layout = TestLevels.BuildLayout(
            startSnake: snake,
            rocks:
            [
                new Position(5, 3),
                new Position(10, 10),
                new Position(18, 18),
            ],
            portals: [new PortalPair('A', new Position(4, 4), new Position(12, 12))]);
        var guards = new[] { new GuardState(0, new Position(18, 18)) };

        var buffer = RenderTestData.Render(
            definition,
            layout,
            snake,
            apple: new Position(10, 10),
            guards: guards,
            seenStatic: [new Position(10, 10)],
            tick: 0);

        // Znotraj vidnega polmera: vse je Lit.
        Assert.Equal(Visibility.Lit, buffer[5, 3].Visibility);
        Assert.Equal("#", buffer[5, 3].Glyph);
        Assert.Equal(RenderBuffer.RockColor, buffer[5, 3].Foreground);
        Assert.Equal(Visibility.Lit, buffer[5, 3].Visibility);

        // Spomnjena statična skala ohrani znak, dobi zatemnjeno barvo in ne razkrije jabolka.
        Assert.Equal(Visibility.Remembered, buffer[10, 10].Visibility);
        Assert.Equal("#", buffer[10, 10].Glyph);
        Assert.Equal(SkinEffectPainter.Dim(RenderBuffer.RockColor), buffer[10, 10].Foreground);
        Assert.NotEqual(RenderBuffer.RockColor, buffer[10, 10].Foreground);

        // Hidden celica je prazna in ne razkrije stražarja.
        Assert.Equal(Visibility.Hidden, buffer[18, 18].Visibility);
        Assert.Equal(" ", buffer[18, 18].Glyph);

        // Skala zunaj vidnega polja in brez spomina je prav tako skrita.
        Assert.Equal(Visibility.Hidden, buffer[1, 18].Visibility);
        Assert.Equal(" ", buffer[1, 18].Glyph);

        // Dinamična vsebina zunaj vidnega polja je skrita.
        Assert.Equal(Visibility.Hidden, buffer[12, 12].Visibility);
        Assert.Equal(" ", buffer[12, 12].Glyph);

        // Enak posnetek brez megle vse prikaže kot Lit.
        var clearDefinition = definition with { Mechanics = new MechanicSet(Fog: false) };
        var clear = RenderTestData.Render(
            clearDefinition,
            layout,
            snake,
            apple: new Position(10, 10),
            guards: guards,
            seenStatic: [new Position(10, 10)]);
        Assert.Equal(Visibility.Lit, clear[10, 10].Visibility);
        Assert.Equal("*", clear[10, 10].Glyph);
        Assert.Equal(Visibility.Lit, clear[18, 18].Visibility);
        Assert.Equal("◆", clear[18, 18].Glyph);
    }

    [Fact]
    public void AsciiNacin_VsiZnakiSoPod128InUstrezniGlifi()
    {
        var definition = TestLevels.Definition(width: 20, height: 12);
        var snake = new[] { new Position(10, 6), new Position(9, 6), new Position(8, 6) };
        var layout = TestLevels.BuildLayout(
            startSnake: snake,
            rocks: [new Position(2, 2)],
            portals:
            [
                new PortalPair('A', new Position(3, 3), new Position(4, 4)),
                new PortalPair('B', new Position(5, 5), new Position(6, 6)),
            ],
            vents: [new Position(7, 7)],
            ice: [new Position(17, 7)]);
        var dragon = new DragonState(
            [new Position(12, 7), new Position(13, 7), new Position(14, 7), new Position(15, 7)],
            Direction.Left);
        var guards = new[] { new GuardState(0, new Position(11, 7)) };

        var buffer = RenderTestData.Render(
            definition,
            layout,
            snake,
            skin: SkinCatalog.GetById("skin-carska"),
            apple: new Position(16, 7),
            guards: guards,
            dragon: dragon,
            tick: 19,
            ascii: true,
            sparkles: [new TrailSparkle(new Position(1, 1), 20)]);

        Assert.Equal("@", buffer[10, 6].Glyph);
        Assert.Equal("o", buffer[9, 6].Glyph);
        Assert.Equal("*", buffer[16, 7].Glyph);
        Assert.Equal("#", buffer[2, 2].Glyph);
        Assert.Equal("A", buffer[3, 3].Glyph);
        Assert.Equal("A", buffer[4, 4].Glyph);
        Assert.Equal("B", buffer[5, 5].Glyph);
        Assert.Equal("B", buffer[6, 6].Glyph);
        Assert.Equal("^", buffer[7, 7].Glyph);
        Assert.Equal("~", buffer[17, 7].Glyph);
        Assert.Equal("G", buffer[11, 7].Glyph);
        Assert.Equal("D", buffer[12, 7].Glyph);
        Assert.Equal("d", buffer[13, 7].Glyph);
        Assert.Equal("*", buffer[1, 1].Glyph);

        foreach (var cell in buffer.Cells)
        {
            Assert.All(cell.Glyph, ch => Assert.True(ch < 128, $"Znak '{ch}' ({(int)ch}) ni ASCII."));
        }
    }

    [Fact]
    public void Gradnja_JeDeterministicnaInNeSpreminjaPosnetka()
    {
        var definition = TestLevels.Definition(width: 12, height: 10);
        var snake = new[] { new Position(6, 5), new Position(5, 5), new Position(4, 5) };
        var layout = TestLevels.BuildLayout(
            startSnake: snake,
            rocks: [new Position(1, 1)],
            vents: [new Position(2, 2)]);
        var snapshot = RenderTestData.Snapshot(
            definition,
            layout,
            snake,
            apple: new Position(7, 7),
            guards: [new GuardState(0, new Position(3, 3))],
            tick: 10);
        var before = RenderTestData.Snapshot(
            definition,
            layout,
            snake,
            apple: new Position(7, 7),
            guards: [new GuardState(0, new Position(3, 3))],
            tick: 10);
        var skin = SkinCatalog.GetById("skin-rubinska");
        var sparkles = new[] { new TrailSparkle(new Position(1, 5), 11) };

        var first = RenderBuffer.FromSnapshot(snapshot, skin, new RenderOptions(asciiMode: false), sparkles);
        var second = RenderBuffer.FromSnapshot(snapshot, skin, new RenderOptions(asciiMode: false), sparkles);

        Assert.Equal(first, second);
        Assert.Equal(before, snapshot);
        Assert.Equal(skin, SkinCatalog.GetById("skin-rubinska"));
    }

    [Fact]
    public void TrailTracker_BeleziDvaTickaInUpoStevaRast()
    {
        var definition = TestLevels.Definition();
        var layout = TestLevels.BuildLayout();
        var tracker = new TrailTracker();

        static GameSnapshot Snap(int tick, params Position[] snake) =>
            RenderTestData.Snapshot(TestLevels.Definition(), TestLevels.BuildLayout(), snake, tick: tick);

        Assert.Empty(tracker.Observe(Snap(0, new(5, 5), new(4, 5), new(3, 5))));

        var tick1 = tracker.Observe(Snap(1, new(6, 5), new(5, 5), new(4, 5)));
        var spark1 = Assert.Single(tick1);
        Assert.Equal(new Position(3, 5), spark1.Position);
        Assert.Equal(3, spark1.ExpiresAtTick);

        var tick2 = tracker.Observe(Snap(2, new(7, 5), new(6, 5), new(5, 5)));
        Assert.Equal(2, tick2.Length);
        Assert.Contains(tick2, s => s.Position == new Position(3, 5) && s.ExpiresAtTick == 3);
        Assert.Contains(tick2, s => s.Position == new Position(4, 5) && s.ExpiresAtTick == 4);

        // Tick 3: iskra iz ticka 1 je potekla, iskra iz ticka 2 še traja.
        var tick3 = tracker.Observe(Snap(3, new(8, 5), new(7, 5), new(6, 5)));
        Assert.DoesNotContain(tick3, s => s.Position == new Position(3, 5));
        Assert.Contains(tick3, s => s.Position == new Position(4, 5));
        Assert.Contains(tick3, s => s.Position == new Position(5, 5));

        // Rast: rep se ne premakne, zato nova iskra ne nastane.
        var tick4 = tracker.Observe(Snap(4, new(9, 5), new(8, 5), new(7, 5), new(6, 5)));
        Assert.DoesNotContain(tick4, s => s.Position == new Position(6, 5));
        Assert.Contains(tick4, s => s.Position == new Position(5, 5));

        // Ponovno opazovanje istega posnetka ne podvoji isker.
        var repeated = tracker.Observe(Snap(4, new(9, 5), new(8, 5), new(7, 5), new(6, 5)));
        Assert.Equal(tick4.ToArray(), repeated.ToArray());

        // Tick 5: prejšnje iskre so potekle, nova iskra je le na pravkar zapuščenem repu.
        var tick5 = tracker.Observe(Snap(5, new(10, 5), new(9, 5), new(8, 5), new(7, 5)));
        var only = Assert.Single(tick5);
        Assert.Equal(new Position(6, 5), only.Position);
        Assert.Equal(7, only.ExpiresAtTick);

        // Reset oziroma nov tick manjši od prejšnjega počisti sled.
        Assert.NotEmpty(tracker.Observe(Snap(6, new(11, 5), new(10, 5), new(9, 5), new(8, 5))));
        Assert.Empty(tracker.Observe(Snap(0, new(5, 5), new(4, 5), new(3, 5))));
        Assert.Empty(tracker.Sparkles);
    }
}
