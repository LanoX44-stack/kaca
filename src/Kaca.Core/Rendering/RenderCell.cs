namespace Kaca.Core.Rendering;

/// <summary>Vidnost celice v izrisu; megla vpliva samo na izris, ne na pravila.</summary>
public enum Visibility
{
    Lit = 0,
    Remembered = 1,
    Hidden = 2,
}

/// <summary>Ena celica abstraktnega modela slike. Ne vsebuje ANSI escape sekvenc.</summary>
public sealed record RenderCell(
    string Glyph = " ",
    string Foreground = RenderCell.EmptyForeground,
    string? Background = null,
    bool Bold = false,
    Visibility Visibility = Visibility.Lit)
{
    public const string EmptyForeground = "#E2E8F0";
}
