using System.Collections.Immutable;
using Kaca.Core.Common;

namespace Kaca.Core.Skins;

/// <summary>Normativni katalog desetih skinov, razvrščenih po nivojih 0–9.&lt;/summary&gt;
public static class SkinCatalog
{
    public const int ExpectedCount = 10;
    public const string StartingSkinId = "skin-zelena";
    public const string AsciiHead = SkinDefinition.AsciiHead;
    public const string AsciiBody = SkinDefinition.AsciiBody;

    public static ImmutableArray<SkinDefinition> All { get; } = CreateAll();

    public static string ResolveHeadGlyph(SkinDefinition skin, bool ascii)
    {
        ArgumentNullException.ThrowIfNull(skin);
        return ascii ? AsciiHead : skin.HeadGlyph;
    }

    public static string ResolveBodyGlyph(SkinDefinition skin, bool ascii)
    {
        ArgumentNullException.ThrowIfNull(skin);
        return ascii ? AsciiBody : skin.BodyGlyph;
    }

    public static SkinDefinition? FindById(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }

        foreach (var skin in All)
        {
            if (string.Equals(skin.Id, id, StringComparison.Ordinal))
            {
                return skin;
            }
        }

        return null;
    }

    public static SkinDefinition GetById(string id)
    {
        return FindById(id) ?? throw new KeyNotFoundException($"Skin z ID '{id}' ne obstaja.");
    }

    /// <summary>Vrne skin, ki se odklene z dokončanjem dane stopnje (1–9), ali null, če ga ni.&lt;/summary&gt;
    public static SkinDefinition? FindForLevel(int level)
    {
        foreach (var skin in All)
        {
            if (skin.UnlockLevel == level)
            {
                return skin;
            }
        }

        return null;
    }

    /// <summary>Preveri celovitost kataloga; vrne opisno napako ob prvi kršitvi.&lt;/summary&gt;
    public static Result Validate(ImmutableArray<SkinDefinition> skins)
    {
        if (skins.IsDefault)
        {
            return Result.Fail("Katalog skinov ne sme biti prazen; pričakovanih je natanko 10 skinov.");
        }

        if (skins.Length != ExpectedCount)
        {
            return Result.Fail($"Katalog mora vsebovati natanko {ExpectedCount} skinov (najdenih {skins.Length}).");
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < skins.Length; i++)
        {
            var skin = skins[i];
            if (skin is null)
            {
                return Result.Fail($"Skin na mestu {i} je null.");
            }

            if (string.IsNullOrWhiteSpace(skin.Id))
            {
                return Result.Fail($"Skin na mestu {i} mora imeti neprazen ID.");
            }

            if (!ids.Add(skin.Id))
            {
                return Result.Fail($"Podvojen ID skina: '{skin.Id}'.");
            }

            if (skin.Tier != i)
            {
                return Result.Fail($"Skin '{skin.Id}' mora imeti nivo {i} (ima {skin.Tier}); skini morajo biti razvrščeni po nivojih 0–9.");
            }

            if (i == 0)
            {
                if (skin.UnlockLevel is not null)
                {
                    return Result.Fail($"Začetni skin '{skin.Id}' ne sme imeti pogoja odklenitve (UnlockLevel mora biti null).");
                }
            }
            else if (skin.UnlockLevel != i)
            {
                return Result.Fail($"Skin '{skin.Id}' z nivojem {i} mora biti vezan na stopnjo {i} (UnlockLevel je {skin.UnlockLevel?.ToString() ?? "null"}).");
            }

            if (string.IsNullOrWhiteSpace(skin.Name))
            {
                return Result.Fail($"Skin '{skin.Id}' mora imeti neprazno ime.");
            }

            if (string.IsNullOrWhiteSpace(skin.HeadGlyph) || string.IsNullOrWhiteSpace(skin.BodyGlyph))
            {
                return Result.Fail($"Skin '{skin.Id}' mora imeti neprazna glifa glave in telesa.");
            }

            if (!Enum.IsDefined(skin.Effect))
            {
                return Result.Fail($"Skin '{skin.Id}' ima neznan učinek {(int)skin.Effect}.");
            }

            if (skin.Palette is null)
            {
                return Result.Fail($"Skin '{skin.Id}' mora imeti paleto.");
            }

            var palette = skin.Palette.Validate();
            if (palette.IsFailure)
            {
                return Result.Fail($"Skin '{skin.Id}': {palette.Error}");
            }

            if (skin.Effect == SkinEffect.Aurora && !skin.Palette.HasAurora)
            {
                return Result.Fail($"Skin '{skin.Id}' z učinkom Aurora mora imeti neprazno paleto Aurora.");
            }
        }

        var hasStartingSkin = false;
        foreach (var skin in skins)
        {
            if (string.Equals(skin.Id, StartingSkinId, StringComparison.Ordinal) && skin.Tier == 0)
            {
                hasStartingSkin = true;
            }
        }

        if (!hasStartingSkin)
        {
            return Result.Fail($"Katalog mora vsebovati začetni skin '{StartingSkinId}' na nivoju 0.");
        }

        return Result.Ok();
    }

    private static ImmutableArray<SkinDefinition> CreateAll()
    {
        ImmutableArray<SkinDefinition> all =
        [
            new SkinDefinition(
                "skin-zelena",
                0,
                "Zelena",
                null,
                new SkinPalette("#4ADE80", "#22C55E", "#15803D", "#BBF7D0"),
                "●",
                "○",
                SkinEffect.None,
                "Klasična zelena kača s travnika."),
            new SkinDefinition(
                "skin-bakrena",
                1,
                "Bakrena",
                1,
                new SkinPalette("#E8A06A", "#C8753F", "#8B4A24", "#FFD8B0"),
                "◆",
                "◇",
                SkinEffect.Sheen,
                "Topla bakrena lestvica z leskom."),
            new SkinDefinition(
                "skin-srebrna",
                2,
                "Srebrna",
                2,
                new SkinPalette("#F1F5F9", "#CBD5E1", "#8492A6", "#FFFFFF"),
                "✦",
                "○",
                SkinEffect.Glint,
                "Srebrna kača, ki se blešči na vsakem četrtem členu."),
            new SkinDefinition(
                "skin-zlata",
                3,
                "Zlata",
                3,
                new SkinPalette("#FFD447", "#F5B700", "#A66A00", "#FFF3B0"),
                "★",
                "●",
                SkinEffect.Sheen,
                "Zlata kača z bleščečim leskom."),
            new SkinDefinition(
                "skin-smaragdna",
                4,
                "Smaragdna",
                4,
                new SkinPalette("#34D399", "#10B981", "#065F46", "#A7F3D0"),
                "❖",
                "◆",
                SkinEffect.Glint,
                "Dragocena smaragdna kača z bleščico."),
            new SkinDefinition(
                "skin-safirna",
                5,
                "Safirna",
                5,
                new SkinPalette("#60A5FA", "#3B82F6", "#1E3A8A", "#BFDBFE"),
                "✧",
                "○",
                SkinEffect.Pulse,
                "Safirna kača, katere sijaj utripa v ritmu."),
            new SkinDefinition(
                "skin-rubinska",
                6,
                "Rubinska",
                6,
                new SkinPalette("#FB7185", "#EF4444", "#7F1D1D", "#FECDD3"),
                "♥",
                "●",
                SkinEffect.Sparkle,
                "Rubinska kača za sabo pušča iskre."),
            new SkinDefinition(
                "skin-kraljevska",
                7,
                "Kraljevska",
                7,
                new SkinPalette("#C084FC", "#8B5CF6", "#4C1D95", "#FFD447"),
                "♛",
                "●",
                SkinEffect.Crown,
                "Kraljevska kača z zlato krono na glavi."),
            new SkinDefinition(
                "skin-cesarska",
                8,
                "Cesarska",
                8,
                new SkinPalette("#FFD447", "#DC2626", "#7F1D1D", "#FFFBEB"),
                "♚",
                "◆",
                SkinEffect.Ermine,
                "Cesarska kača z zlatim sijajem in hermelinom."),
            new SkinDefinition(
                "skin-carska",
                9,
                "Carska",
                9,
                new SkinPalette(
                    "#FFFFFF",
                    "#FFD447",
                    "#7C3AED",
                    "#7DF9FF",
                    ["#FF4D6D", "#FF9F1C", "#FFD447", "#2EE6A6", "#4DA6FF", "#9B5CFF"]),
                "✹",
                "●",
                SkinEffect.Aurora,
                "Carska kača z avroro vseh barv."),
        ];

        var validation = Validate(all);
        if (validation.IsFailure)
        {
            throw new InvalidOperationException($"Katalog skinov ni veljaven: {validation.Error}");
        }

        return all;
    }
}
