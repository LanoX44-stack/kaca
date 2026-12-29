using System.Collections.Immutable;
using Kaca.Core.Skins;

namespace Kaca.Tests;

public sealed class SkinCatalogTests
{
    [Fact]
    public void Katalog_UstrezaBlueprintuLestvice()
    {
        (string Id, int Tier, string Name, int? Unlock, string HeadGlyph, string BodyGlyph, string Head, string Body, string BodyAlt, string Accent, SkinEffect Effect)[] expected =
        [
            ("skin-zelena", 0, "Zelena", null, "●", "○", "#4ADE80", "#22C55E", "#15803D", "#BBF7D0", SkinEffect.None),
            ("skin-bakrena", 1, "Bakrena", 1, "◆", "◇", "#E8A06A", "#C8753F", "#8B4A24", "#FFD8B0", SkinEffect.Sheen),
            ("skin-srebrna", 2, "Srebrna", 2, "✦", "○", "#F1F5F9", "#CBD5E1", "#8492A6", "#FFFFFF", SkinEffect.Glint),
            ("skin-zlata", 3, "Zlata", 3, "★", "●", "#FFD447", "#F5B700", "#A66A00", "#FFF3B0", SkinEffect.Sheen),
            ("skin-smaragdna", 4, "Smaragdna", 4, "❖", "◆", "#34D399", "#10B981", "#065F46", "#A7F3D0", SkinEffect.Glint),
            ("skin-safirna", 5, "Safirna", 5, "✧", "○", "#60A5FA", "#3B82F6", "#1E3A8A", "#BFDBFE", SkinEffect.Pulse),
            ("skin-rubinska", 6, "Rubinska", 6, "♥", "●", "#FB7185", "#EF4444", "#7F1D1D", "#FECDD3", SkinEffect.Sparkle),
            ("skin-kraljevska", 7, "Kraljevska", 7, "♛", "●", "#C084FC", "#8B5CF6", "#4C1D95", "#FFD447", SkinEffect.Crown),
            ("skin-cesarska", 8, "Cesarska", 8, "♚", "◆", "#FFD447", "#DC2626", "#7F1D1D", "#FFFBEB", SkinEffect.Ermine),
            ("skin-carska", 9, "Carska", 9, "✹", "●", "#FFFFFF", "#FFD447", "#7C3AED", "#7DF9FF", SkinEffect.Aurora),
        ];

        Assert.Equal(10, SkinCatalog.All.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            var e = expected[i];
            var skin = SkinCatalog.All[i];

            Assert.Equal(e.Id, skin.Id);
            Assert.Equal(e.Tier, skin.Tier);
            Assert.Equal(i, skin.Tier);
            Assert.Equal(e.Name, skin.Name);
            Assert.Equal(e.Unlock, skin.UnlockLevel);
            if (e.Tier >= 1)
            {
                Assert.Equal(e.Tier, skin.UnlockLevel);
            }
            else
            {
                Assert.Null(skin.UnlockLevel);
            }

            Assert.Equal(e.HeadGlyph, skin.HeadGlyph);
            Assert.Equal(e.BodyGlyph, skin.BodyGlyph);
            Assert.Equal(e.Head, skin.Palette.Head);
            Assert.Equal(e.Body, skin.Palette.Body);
            Assert.Equal(e.BodyAlt, skin.Palette.BodyAlt);
            Assert.Equal(e.Accent, skin.Palette.Accent);
            Assert.Equal(e.Effect, skin.Effect);
            Assert.False(string.IsNullOrWhiteSpace(skin.Description));

            Assert.True(SkinPalette.IsValidHex(skin.Palette.Head));
            Assert.True(SkinPalette.IsValidHex(skin.Palette.Body));
            Assert.True(SkinPalette.IsValidHex(skin.Palette.BodyAlt));
            Assert.True(SkinPalette.IsValidHex(skin.Palette.Accent));
            foreach (var color in skin.Palette.AuroraColors)
            {
                Assert.True(SkinPalette.IsValidHex(color));
            }
        }

        var carska = SkinCatalog.All[^1];
        Assert.Equal(
            new[] { "#FF4D6D", "#FF9F1C", "#FFD447", "#2EE6A6", "#4DA6FF", "#9B5CFF" },
            carska.Palette.Aurora.ToArray());
        Assert.True(SkinCatalog.Validate(SkinCatalog.All).IsSuccess);
    }

    [Fact]
    public void Odklepanje_JeVezanoNaIstoimenskoStopnjo()
    {
        Assert.Equal("skin-zelena", SkinCatalog.All[0].Id);
        Assert.Null(SkinCatalog.All[0].UnlockLevel);

        for (var level = 1; level <= 9; level++)
        {
            var skin = SkinCatalog.FindForLevel(level);
            Assert.NotNull(skin);
            Assert.Equal(level, skin!.UnlockLevel);
            Assert.Equal(level, skin.Tier);
        }

        Assert.Null(SkinCatalog.FindForLevel(0));
        Assert.Null(SkinCatalog.FindForLevel(10));
        Assert.Equal("skin-carska", SkinCatalog.FindForLevel(9)!.Id);
        Assert.Equal("skin-zelena", SkinCatalog.GetById("skin-zelena").Id);
        Assert.Null(SkinCatalog.FindById("skin-neobstaja"));
        Assert.Throws<KeyNotFoundException>(() => SkinCatalog.GetById("skin-neobstaja"));
    }

    [Fact]
    public void AsciiNadomestki_SoVednoEnaki_NeGledeNaSkin()
    {
        Assert.Equal("@", SkinCatalog.AsciiHead);
        Assert.Equal("o", SkinCatalog.AsciiBody);
        Assert.Equal("@", SkinDefinition.AsciiHead);
        Assert.Equal("o", SkinDefinition.AsciiBody);

        foreach (var skin in SkinCatalog.All)
        {
            var asciiHead = SkinCatalog.ResolveHeadGlyph(skin, ascii: true);
            var asciiBody = SkinCatalog.ResolveBodyGlyph(skin, ascii: true);
            Assert.Equal("@", asciiHead);
            Assert.Equal("o", asciiBody);
            Assert.Equal("@", skin.GlyphForHead(ascii: true));
            Assert.Equal("o", skin.GlyphForBody(ascii: true));
            Assert.Equal(skin.HeadGlyph, skin.GlyphForHead(ascii: false));
            Assert.Equal(skin.BodyGlyph, skin.GlyphForBody(ascii: false));
            Assert.Equal(skin.HeadGlyph, SkinCatalog.ResolveHeadGlyph(skin, ascii: false));
            Assert.Equal(skin.BodyGlyph, SkinCatalog.ResolveBodyGlyph(skin, ascii: false));
        }
    }

    [Fact]
    public void Validacija_ZavrnePodvojenId()
    {
        var skins = SkinCatalog.All.SetItem(1, SkinCatalog.All[1] with { Id = SkinCatalog.All[0].Id });

        var result = SkinCatalog.Validate(skins);

        Assert.True(result.IsFailure);
        Assert.Contains("Podvojen ID", result.Error);
    }

    [Fact]
    public void Validacija_ZavrneNeznanUcinek()
    {
        var skins = SkinCatalog.All.SetItem(2, SkinCatalog.All[2] with { Effect = (SkinEffect)99 });

        var result = SkinCatalog.Validate(skins);

        Assert.True(result.IsFailure);
        Assert.Contains("neznan učinek", result.Error);
    }

    [Fact]
    public void Validacija_ZavrneNapavenNivo()
    {
        var wrongTier = SkinCatalog.Validate(SkinCatalog.All.SetItem(3, SkinCatalog.All[3] with { Tier = 4 }));
        Assert.True(wrongTier.IsFailure);
        Assert.Contains("nivo", wrongTier.Error);

        var wrongUnlock = SkinCatalog.Validate(SkinCatalog.All.SetItem(3, SkinCatalog.All[3] with { UnlockLevel = 4 }));
        Assert.True(wrongUnlock.IsFailure);
        Assert.Contains("vezan na stopnjo", wrongUnlock.Error);

        var startingWithUnlock = SkinCatalog.Validate(SkinCatalog.All.SetItem(0, SkinCatalog.All[0] with { UnlockLevel = 1 }));
        Assert.True(startingWithUnlock.IsFailure);
        Assert.Contains("UnlockLevel", startingWithUnlock.Error);

        var unlockedWithoutLevel = SkinCatalog.Validate(SkinCatalog.All.SetItem(4, SkinCatalog.All[4] with { UnlockLevel = null }));
        Assert.True(unlockedWithoutLevel.IsFailure);
    }

    [Fact]
    public void Validacija_ZavrneNapachoBarvoInNapacnoStevilo()
    {
        var badColor = SkinCatalog.Validate(SkinCatalog.All.SetItem(
            1,
            SkinCatalog.All[1] with { Palette = SkinCatalog.All[1].Palette with { Body = "zelena" } }));
        Assert.True(badColor.IsFailure);
        Assert.Contains("#RRGGBB", badColor.Error);

        var badAurora = SkinCatalog.Validate(SkinCatalog.All.SetItem(
            9,
            SkinCatalog.All[9] with { Palette = SkinCatalog.All[9].Palette with { Aurora = ["#12345"] } }));
        Assert.True(badAurora.IsFailure);

        var missingAurora = SkinCatalog.Validate(SkinCatalog.All.SetItem(
            9,
            SkinCatalog.All[9] with { Palette = SkinCatalog.All[9].Palette with { Aurora = default } }));
        Assert.True(missingAurora.IsFailure);

        var tooFew = SkinCatalog.Validate(SkinCatalog.All.RemoveAt(0));
        Assert.True(tooFew.IsFailure);
        Assert.Contains("natanko 10 skinov", tooFew.Error);

        var tooMany = SkinCatalog.Validate(SkinCatalog.All.Add(SkinCatalog.All[0]));
        Assert.True(tooMany.IsFailure);
        Assert.Contains("natanko 10", tooMany.Error);

        var defaultArray = SkinCatalog.Validate(default);
        Assert.True(defaultArray.IsFailure);
    }

    [Fact]
    public void ValidacijaHex_PreveriObliko()
    {
        Assert.True(SkinPalette.IsValidHex("#FFD447"));
        Assert.True(SkinPalette.IsValidHex("#ffd447"));
        Assert.True(SkinPalette.ValidateHex("#000000").IsSuccess);

        Assert.False(SkinPalette.IsValidHex("FFD447"));
        Assert.False(SkinPalette.IsValidHex("#FFD44"));
        Assert.False(SkinPalette.IsValidHex("#FFD4477"));
        Assert.False(SkinPalette.IsValidHex("#GGD447"));
        Assert.False(SkinPalette.IsValidHex(null));
        Assert.False(SkinPalette.ValidateHex("rdeča", "Head").IsSuccess);
        Assert.Contains("#RRGGBB", SkinPalette.ValidateHex("rdeča", "Head").Error);
    }

    [Fact]
    public void Paleta_EnakostJeVsebinska_TudiZaAvroro()
    {
        var first = new SkinPalette("#FFFFFF", "#FFD447", "#7C3AED", "#7DF9FF", ["#FF4D6D", "#FF9F1C"]);
        var second = new SkinPalette("#FFFFFF", "#FFD447", "#7C3AED", "#7DF9FF", ["#FF4D6D", "#FF9F1C"]);
        var different = new SkinPalette("#FFFFFF", "#FFD447", "#7C3AED", "#7DF9FF", ["#FF9F1C", "#FF4D6D"]);

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.NotEqual(first, different);
    }
}
