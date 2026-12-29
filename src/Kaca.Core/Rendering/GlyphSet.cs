using Kaca.Core.Mechanics;

namespace Kaca.Core.Rendering;

/// <summary>Unicode in ASCII glifi za statično in dinamično vsebino mreže.</summary>
public sealed class GlyphSet
{
    public static GlyphSet Unicode { get; } = new(ascii: false);

    public static GlyphSet Ascii { get; } = new(ascii: true);

    private GlyphSet(bool ascii)
    {
        IsAscii = ascii;
    }

    public bool IsAscii { get; }

    public static GlyphSet ForMode(bool ascii) => ascii ? Ascii : Unicode;

    public string Apple => "*";

    public string Rock => "#";

    public string PortalUnicode => "◈";

    public string Ice => IsAscii ? "~" : "❄";

    public string Guard => IsAscii ? "G" : "◆";

    public string DragonHead => "D";

    public string DragonBody => "d";

    public string Sparkle => IsAscii ? "*" : "✦";

    public string Empty => " ";

    public string Portal(char pairLabel) => IsAscii ? pairLabel.ToString() : PortalUnicode;

    public string Vent(int tick) => FireVents.DisplayGlyph(tick, IsAscii);

    public string SnakeHead(string unicodeGlyph) => IsAscii ? "@" : unicodeGlyph;

    public string SnakeBody(string unicodeGlyph) => IsAscii ? "o" : unicodeGlyph;
}
