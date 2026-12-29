namespace Kaca.Core.Skins;

/// <summary>Normativna definicija skina iz lestvice skinov. UnlockLevel je edini vir resnice za povezavo skin–stopnja.&lt;/summary&gt;
public sealed record SkinDefinition(
    string Id,
    int Tier,
    string Name,
    int? UnlockLevel,
    SkinPalette Palette,
    string HeadGlyph,
    string BodyGlyph,
    SkinEffect Effect,
    string Description)
{
    public const string AsciiHead = "@";
    public const string AsciiBody = "o";

    /// <summary>Glif glave glede na način izrisa.&lt;/summary&gt;
    public string GlyphForHead(bool ascii) => ascii ? AsciiHead : HeadGlyph;

    /// <summary>Glif telesa glede na način izrisa.&lt;/summary&gt;
    public string GlyphForBody(bool ascii) => ascii ? AsciiBody : BodyGlyph;
}
