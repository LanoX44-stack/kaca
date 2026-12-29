namespace Kaca.Cli.Rendering;

/// <summary>Barve in glifi uporabniškega vmesnika; ASCII različica ne uporablja Unicode okvirjev.</summary>
public sealed class AnsiTheme
{
    public static AnsiTheme Unicode { get; } = new(ascii: false);

    public static AnsiTheme Ascii { get; } = new(ascii: true);

    private AnsiTheme(bool ascii)
    {
        IsAscii = ascii;
    }

    public bool IsAscii { get; }

    public static AnsiTheme ForMode(bool ascii) => ascii ? Ascii : Unicode;

    public string TopLeft => IsAscii ? "+" : "┌";

    public string TopRight => IsAscii ? "+" : "┐";

    public string BottomLeft => IsAscii ? "+" : "└";

    public string BottomRight => IsAscii ? "+" : "┘";

    public string Horizontal => IsAscii ? "-" : "─";

    public string Vertical => IsAscii ? "|" : "│";

    public string SelectedMarker => ">";

    public string CompletedMark => IsAscii ? "v" : "✓";

    public string LockedMark => IsAscii ? "x" : "Z";

    public string ActiveMark => IsAscii ? "v" : "✓";

    public string LockGlyph => IsAscii ? "x" : "⚿";

    public const string TitleColor = "#FFD447";
    public const string AccentColor = "#FFD447";
    public const string TextColor = "#E2E8F0";
    public const string MutedColor = "#94A3B8";
    public const string BorderColor = "#64748B";
    public const string SelectedColor = "#7DF9FF";
    public const string SuccessColor = "#4ADE80";
    public const string ErrorColor = "#F87171";
    public const string WarningColor = "#F59E0B";
    public const string PanelColor = "#CBD5E1";
}
