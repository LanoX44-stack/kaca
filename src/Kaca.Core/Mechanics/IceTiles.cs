using Kaca.Core.Game;
using Kaca.Core.Levels;

namespace Kaca.Core.Mechanics;

/// <summary>Pravila ledenih plošč (stopnja 6). Led je lastnost polja, ne blokada.&lt;/summary&gt;
public static class IceTiles
{
    public static bool IsIce(LevelLayout layout, Position position) =>
        layout.IceTiles.Count > 0 && layout.IceTiles.Contains(position);

    /// <summary>Ali se tick začne z glavo na ledenem polju (in torej sledi drugi eno-poljski korak).&lt;/summary&gt;
    public static bool ShouldSlide(LevelLayout layout, Position headBeforeMove) => IsIce(layout, headBeforeMove);
}
