using Kaca.Core.Game;
using Kaca.Core.Rendering;
using Kaca.Core.Skins;

namespace Kaca.Tests;

public sealed class SkinEffectTests
{
    private static readonly Position[] Snake =
    [
        new(6, 5),
        new(5, 5),
        new(4, 5),
        new(3, 5),
        new(2, 5),
        new(1, 5),
        new(0, 5),
    ];

    private static RenderBuffer Render(
        string skinId,
        int tick = 10,
        bool ascii = false,
        Position[]? snake = null,
        TrailSparkle[]? sparkles = null)
    {
        var definition = TestLevels.Definition(width: 10, height: 10);
        var usedSnake = snake ?? Snake;
        var layout = TestLevels.BuildLayout(startSnake: usedSnake);
        var skin = SkinCatalog.GetById(skinId);
        var snapshot = RenderTestData.Snapshot(
            definition,
            layout,
            usedSnake,
            apple: new Position(9, 9),
            tick: tick);
        return RenderBuffer.FromSnapshot(
            snapshot,
            skin,
            new RenderOptions(ascii),
            sparkles);
    }

    [Fact]
    public void None_EnakomernaPaletaBrezUcinka()
    {
        var skin = SkinCatalog.GetById("skin-zelena");
        var buffer = Render(skin.Id, tick: 10);

        Assert.Equal("●", buffer[6, 5].Glyph);
        Assert.Equal(skin.Palette.Head, buffer[6, 5].Foreground);
        Assert.False(buffer[6, 5].Bold);
        Assert.Null(buffer[6, 5].Background);

        Assert.Equal("○", buffer[5, 5].Glyph);
        Assert.Equal(skin.Palette.Body, buffer[5, 5].Foreground);
        Assert.Equal(skin.Palette.BodyAlt, buffer[0, 5].Foreground);
        Assert.NotEqual(skin.Palette.Body, buffer[3, 5].Foreground);
        Assert.NotEqual(skin.Palette.BodyAlt, buffer[3, 5].Foreground);
        Assert.False(SkinEffectPainter.SupportsTrailSparkles(skin));
    }

    [Fact]
    public void Sheen_VsakTretjiSegmentJePoudarjen()
    {
        var skin = SkinCatalog.GetById("skin-bakrena");
        Assert.Equal(SkinEffect.Sheen, skin.Effect);
        var buffer = Render(skin.Id);

        Assert.Equal(skin.Palette.Head, buffer[6, 5].Foreground);
        Assert.Equal(skin.Palette.Body, buffer[5, 5].Foreground);
        Assert.NotEqual(skin.Palette.Accent, buffer[5, 5].Foreground);
        Assert.Equal(skin.Palette.Accent, buffer[3, 5].Foreground); // 3. segment telesa
        Assert.NotEqual(skin.Palette.Accent, buffer[4, 5].Foreground);
        Assert.Equal(skin.Palette.Accent, buffer[0, 5].Foreground); // 6. segment telesa
        Assert.True(SkinEffectPainter.Body(skin, 3, 6, 10).Foreground == skin.Palette.Accent);
        Assert.False(SkinEffectPainter.Body(skin, 2, 6, 10).Foreground == skin.Palette.Accent);
    }

    [Fact]
    public void Glint_VsakCetrtiSegmentInSvetlejsaGlava()
    {
        var skin = SkinCatalog.GetById("skin-srebrna");
        Assert.Equal(SkinEffect.Glint, skin.Effect);
        var buffer = Render(skin.Id);

        Assert.True(buffer[6, 5].Bold);
        Assert.Equal(SkinEffectPainter.Lighten(skin.Palette.Head, 0.12), buffer[6, 5].Foreground);
        Assert.NotEqual(skin.Palette.Accent, buffer[5, 5].Foreground);
        Assert.NotEqual(skin.Palette.Accent, buffer[4, 5].Foreground);
        Assert.NotEqual(skin.Palette.Accent, buffer[3, 5].Foreground);
        Assert.Equal(skin.Palette.Accent, buffer[2, 5].Foreground); // 4. segment telesa
    }

    [Fact]
    public void Pulse_BarvaSeSpreminjaSTickomInJeDeterministicna()
    {
        var skin = SkinCatalog.GetById("skin-safirna");
        Assert.Equal(SkinEffect.Pulse, skin.Effect);

        var at10 = Render(skin.Id, tick: 10);
        var at10Again = Render(skin.Id, tick: 10);
        var at0 = Render(skin.Id, tick: 0);

        Assert.Equal(at10, at10Again);
        Assert.NotEqual(at0[6, 5].Foreground, at10[6, 5].Foreground);
        Assert.NotEqual(at0[4, 5].Foreground, at10[4, 5].Foreground);
        Assert.NotEqual(skin.Palette.Body, at10[4, 5].Foreground);
        Assert.Equal(
            SkinEffectPainter.AdjustBrightness(skin.Palette.Head, 0.8 + 0.2 * Math.Sin(10 / 4d)),
            at10[6, 5].Foreground);
    }

    [Fact]
    public void Sparkle_DodaIskreNaZapuscenihRepihZaDvaTicka()
    {
        var skin = SkinCatalog.GetById("skin-rubinska");
        Assert.Equal(SkinEffect.Sparkle, skin.Effect);
        Assert.True(SkinEffectPainter.SupportsTrailSparkles(skin));

        var active = new[] { new TrailSparkle(new Position(8, 5), 11) };
        var buffer = Render(skin.Id, tick: 10, sparkles: active);
        Assert.Equal("✦", buffer[8, 5].Glyph);
        Assert.Equal(skin.Palette.Accent, buffer[8, 5].Foreground);
        Assert.True(buffer[8, 5].Bold);

        var ascii = Render(skin.Id, tick: 10, ascii: true, sparkles: active);
        Assert.Equal("*", ascii[8, 5].Glyph);
        Assert.Equal(skin.Palette.Accent, ascii[8, 5].Foreground);

        // Po dveh tickih (ExpiresAtTick == tick) iskra izgine.
        var expired = Render(skin.Id, tick: 11, sparkles: active);
        Assert.Equal(" ", expired[8, 5].Glyph);

        // Drug učinek isker ne izriše, tudi če prejme isto sled.
        var noSparkle = Render("skin-zelena", tick: 10, sparkles: active);
        Assert.Equal(" ", noSparkle[8, 5].Glyph);
    }

    [Fact]
    public void Sparkle_TrailTrackerInRenderBufferSkupaj()
    {
        var skin = SkinCatalog.GetById("skin-rubinska");
        var definition = TestLevels.Definition(width: 10, height: 10);
        var layout = TestLevels.BuildLayout();
        var tracker = new TrailTracker();

        var before = RenderTestData.Snapshot(
            definition,
            layout,
            [new(5, 5), new(4, 5), new(3, 5)],
            tick: 0);
        Assert.Empty(tracker.Observe(before));
        var beforeBuffer = RenderBuffer.FromSnapshot(before, skin, RenderOptions.Default, tracker.Sparkles);
        Assert.DoesNotContain(beforeBuffer.Cells, cell => cell.Glyph == "✦");

        var moved = RenderTestData.Snapshot(
            definition,
            layout,
            [new(6, 5), new(5, 5), new(4, 5)],
            tick: 1);
        var sparkles = tracker.Observe(moved);
        var rendered = RenderBuffer.FromSnapshot(moved, skin, RenderOptions.Default, sparkles);
        Assert.Equal("✦", rendered[3, 5].Glyph);
        Assert.Equal(skin.Palette.Accent, rendered[3, 5].Foreground);
    }

    [Fact]
    public void Crown_GlavaJePoudarjenaInVsakCetrtiSegmentZlategaTona()
    {
        var skin = SkinCatalog.GetById("skin-kraljevska");
        Assert.Equal(SkinEffect.Crown, skin.Effect);
        var buffer = Render(skin.Id, tick: 10);

        Assert.Equal("♛", buffer[6, 5].Glyph);
        Assert.Equal(skin.Palette.Accent, buffer[6, 5].Foreground);
        Assert.False(buffer[6, 5].Bold);

        Assert.NotEqual(skin.Palette.Accent, buffer[5, 5].Foreground);
        Assert.NotEqual(skin.Palette.Accent, buffer[4, 5].Foreground);
        Assert.NotEqual(skin.Palette.Accent, buffer[3, 5].Foreground);
        Assert.Equal(skin.Palette.Accent, buffer[2, 5].Foreground); // 4. segment telesa

        var emphasised = Render(skin.Id, tick: 12);
        Assert.True(emphasised[6, 5].Bold);
        Assert.Equal(skin.Palette.Accent, emphasised[6, 5].Foreground);
    }

    [Fact]
    public void Ermine_JeHermelinNaTemniPlosciInZlataGlava()
    {
        var skin = SkinCatalog.GetById("skin-cesarska");
        Assert.Equal(SkinEffect.Ermine, skin.Effect);
        var buffer = Render(skin.Id, tick: 10);

        Assert.Equal("♚", buffer[6, 5].Glyph);
        Assert.Equal("#FFD447", buffer[6, 5].Foreground);
        Assert.Equal("#1F2937", buffer[6, 5].Background);
        Assert.True(buffer[6, 5].Bold);

        Assert.Equal(skin.Palette.Accent, buffer[3, 5].Foreground); // 3. segment telesa
        Assert.Equal("#1F2937", buffer[3, 5].Background);
        Assert.Equal("#1F2937", buffer[5, 5].Background);
        Assert.NotEqual("#FFFFFF", buffer[3, 5].Foreground);
        Assert.NotEqual(skin.Palette.Accent, buffer[5, 5].Foreground);
    }

    [Fact]
    public void Aurora_TeloKroznoPremikaPaletoInGlavaJeBelaZlata()
    {
        var skin = SkinCatalog.GetById("skin-carska");
        Assert.Equal(SkinEffect.Aurora, skin.Effect);
        var aurora = skin.Palette.Aurora.ToArray();

        var at0 = Render(skin.Id, tick: 0);
        Assert.Equal(aurora[0], at0[5, 5].Foreground); // 1. segment telesa
        Assert.Equal(aurora[1], at0[4, 5].Foreground); // 2. segment telesa
        Assert.Equal(aurora[5], at0[0, 5].Foreground); // 6. segment telesa = zadnji krog

        var at4 = Render(skin.Id, tick: 4);
        Assert.Equal(aurora[1], at4[5, 5].Foreground);
        Assert.Equal(aurora[2], at4[4, 5].Foreground);

        var at10 = Render(skin.Id, tick: 10);
        Assert.Equal(aurora[2], at10[5, 5].Foreground); // premik za 10 / 4 = 2
        Assert.Equal("#FFFFFF", at10[6, 5].Foreground);
        Assert.Equal("#FFD447", at10[6, 5].Background);
        Assert.True(at10[6, 5].Bold);
        Assert.True(SkinEffectPainter.SupportsTrailSparkles(skin));

        var withSparkle = Render(
            skin.Id,
            tick: 10,
            sparkles: [new TrailSparkle(new Position(8, 5), 11)]);
        Assert.Equal("✦", withSparkle[8, 5].Glyph);
        Assert.Equal(skin.Palette.Accent, withSparkle[8, 5].Foreground);
    }

    [Fact]
    public void VsiUcinki_ObTick10DelujejoINeSpreminjajoPravil()
    {
        foreach (var skin in SkinCatalog.All)
        {
            var buffer = Render(skin.Id, tick: 10);
            Assert.Equal(100, buffer.Cells.Length);
            Assert.NotEqual(" ", buffer[6, 5].Glyph);
            Assert.NotEqual(" ", buffer[5, 5].Glyph);
            Assert.NotEqual(" ", buffer[0, 5].Glyph);
        }

        Assert.Equal(Enum.GetValues<SkinEffect>().Length, SkinCatalog.All.Select(s => s.Effect).Distinct().Count());
    }

    [Fact]
    public void PomozneBarvneFunkcije_SoDeterministicne()
    {
        Assert.Equal("#000000", SkinEffectPainter.InterpolateHex("#000000", "#FFD447", 0));
        Assert.Equal("#FFD447", SkinEffectPainter.InterpolateHex("#000000", "#FFD447", 1));
        Assert.Equal("#808080", SkinEffectPainter.InterpolateHex("#000000", "#FFFFFF", 0.5));
        Assert.Equal("#FFFFFF", SkinEffectPainter.AdjustBrightness("#808080", 2));
        Assert.Equal("#000000", SkinEffectPainter.AdjustBrightness("#000000", 0.5));
        Assert.Equal("#C0C0C0", SkinEffectPainter.AdjustBrightness("#808080", 1.5));
        Assert.Throws<FormatException>(() => SkinEffectPainter.AdjustBrightness("rdeča", 1));
        Assert.Equal("#FFD447", SkinEffectPainter.Gradient("#FFD447", "#000000", 1, 1));
    }
}
