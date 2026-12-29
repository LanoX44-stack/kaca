using System.Globalization;
using System.Text;
using Kaca.Core.Rendering;
using Kaca.Core.Skins;

namespace Kaca.Cli.Rendering;

/// <summary>Rezultat poskusa izrisa.</summary>
public enum RenderResult
{
    Ok = 0,
    TooSmall = 1,
}

/// <summary>Preprost zaslon z naslovom, vrsticami in nogo (meniji, zaključki).</summary>
public sealed record TextScreen(string Title, IReadOnlyList<string> Lines, string? Footer = null);

/// <summary>Vmesnik, ki ga igralna zanka in meniji potrebujejo za izris.</summary>
public interface IGameRenderer
{
    void Enter();

    void Leave();

    RenderResult Draw(RenderBuffer buffer, HudModel hud);

    void DrawText(TextScreen screen);
}

/// <summary>
/// ANSI terminalski izris iz RenderBufferja. Barvni način je odvisen od ConsoleCapabilities;
/// preusmerjen izhod ne dobi nobene ANSI sekvence.
/// </summary>
public sealed class AnsiRenderer : IGameRenderer
{
    public const string TooSmallMessage = "Povečaj okno na najmanj 64 × 24 znakov.";
    public const int MaxColumns = 64;
    public const int MaxRows = 24;

    private static readonly string[] Ansi16Colors =
    [
        "#000000", "#800000", "#008000", "#808000",
        "#000080", "#800080", "#008080", "#C0C0C0",
        "#808080", "#FF0000", "#00FF00", "#FFFF00",
        "#0000FF", "#FF00FF", "#00FFFF", "#FFFFFF",
    ];

    private static readonly int[] CubeLevels = [0, 95, 135, 175, 215, 255];
    private static readonly (int R, int G, int B)[] Xterm256Palette = BuildXterm256Palette();
    private static readonly (int R, int G, int B)[] Basic16Palette = Ansi16Colors.Select(ParseHexTriplet).ToArray();

    private readonly TextWriter _output;
    private readonly ConsoleCapabilities _capabilities;
    private readonly AnsiTheme _theme;
    private int _enterDepth;

    public AnsiRenderer(TextWriter? output = null, ConsoleCapabilities? capabilities = null)
    {
        _output = output ?? Console.Out;
        _capabilities = capabilities ?? ConsoleCapabilities.Detect();
        _theme = AnsiTheme.ForMode(_capabilities.AsciiMode);
    }

    public ConsoleCapabilities Capabilities => _capabilities;

    public AnsiTheme Theme => _theme;

    public void Enter()
    {
        _enterDepth++;
        if (_enterDepth == 1 && _capabilities.UseAnsi)
        {
            _output.Write("\x1b[?1049h\x1b[?25l\x1b[2J\x1b[H");
        }
    }

    public void Leave()
    {
        if (_enterDepth == 0)
        {
            return;
        }

        _enterDepth--;
        if (_enterDepth == 0 && _capabilities.UseAnsi)
        {
            _output.Write("\x1b[0m\x1b[?25h\x1b[?1049l");
        }
    }

    public void DrawText(TextScreen screen)
    {
        ArgumentNullException.ThrowIfNull(screen);

        var builder = new StringBuilder();
        if (_capabilities.UseAnsi)
        {
            builder.Append("\x1b[2J\x1b[H");
        }

        var newLine = _capabilities.UseAnsi ? "\n" : Environment.NewLine;
        builder.Append(Colorize(screen.Title, AnsiTheme.TitleColor, bold: true)).Append(newLine);
        builder.Append(newLine);
        foreach (var line in screen.Lines)
        {
            var selected = line.StartsWith(">", StringComparison.Ordinal);
            builder.Append(selected
                ? Colorize(line, AnsiTheme.SelectedColor, bold: true)
                : Colorize(line, AnsiTheme.TextColor)).Append(newLine);
        }

        if (!string.IsNullOrWhiteSpace(screen.Footer))
        {
            builder.Append(newLine);
            builder.Append(Colorize(screen.Footer, AnsiTheme.MutedColor)).Append(newLine);
        }

        if (!_capabilities.UseAnsi)
        {
            builder.Append(Environment.NewLine);
        }

        // Celoten zaslon v enem samem pisanju; brez utripanja.
        _output.Write(builder.ToString());
    }

    public RenderResult Draw(RenderBuffer buffer, HudModel hud)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentNullException.ThrowIfNull(hud);

        if (_capabilities.IsTooSmall)
        {
            var warning = TooSmallMessage;
            if (_capabilities.UseAnsi)
            {
                warning = "\x1b[2J\x1b[H" + warning;
            }

            if (!_capabilities.UseAnsi)
            {
                warning += Environment.NewLine;
            }

            _output.Write(warning);
            return RenderResult.TooSmall;
        }

        var frame = RenderFrame(buffer, hud);
        if (_capabilities.UseAnsi)
        {
            // Kursor na domačo pozicijo brez čiščenja celega zaslona; en sam Write na frame.
            _output.Write("\x1b[H" + frame);
        }
        else
        {
            _output.Write(frame + Environment.NewLine);
        }

        return RenderResult.Ok;
    }

    /// <summary>Sestavi celoten zaslon brez premikanja kursorja (barvne sekvence le ob podprtih barvah).</summary>
    public string RenderFrame(RenderBuffer buffer, HudModel hud)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentNullException.ThrowIfNull(hud);

        var gridWidth = buffer.Width + 2;
        var panelStart = gridWidth + 2;
        var panelWidth = Math.Clamp(MaxColumns - panelStart, 8, 60);
        var footerRows = 2;
        var totalGridRows = buffer.Height + 2;
        var panelLines = BuildPanelLines(hud, panelWidth);

        var lines = new List<string>(totalGridRows + footerRows);
        for (var row = 0; row < totalGridRows; row++)
        {
            string gridLine;
            if (row == 0)
            {
                gridLine = Colorize(
                    _theme.TopLeft + Repeat(_theme.Horizontal, buffer.Width) + _theme.TopRight,
                    AnsiTheme.BorderColor);
            }
            else if (row == totalGridRows - 1)
            {
                gridLine = Colorize(
                    _theme.BottomLeft + Repeat(_theme.Horizontal, buffer.Width) + _theme.BottomRight,
                    AnsiTheme.BorderColor);
            }
            else
            {
                var y = row - 1;
                var builder = new StringBuilder();
                builder.Append(Colorize(_theme.Vertical, AnsiTheme.BorderColor));
                for (var x = 0; x < buffer.Width; x++)
                {
                    builder.Append(EncodeCell(buffer[x, y]));
                }

                builder.Append(Colorize(_theme.Vertical, AnsiTheme.BorderColor));
                gridLine = builder.ToString();
            }

            var panel = row < panelLines.Count ? panelLines[row] : string.Empty;
            lines.Add(gridLine + "  " + PadVisible(panel, panelWidth));
        }

        var footerLines = new[]
        {
            "Puščice/WASD: premik  P: pavza  R: ponovni zagon",
            "Esc: meni  Q: izhod  Enter: potrditev",
        };
        foreach (var footer in footerLines)
        {
            var fitted = FitPlain(footer, MaxColumns);
            lines.Add(Colorize(fitted, AnsiTheme.MutedColor));
        }

        return string.Join(Environment.NewLine, lines);
    }

    public string Colorize(string text, string? color, bool bold = false)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (_capabilities.ColorDepth == ColorDepth.None || string.IsNullOrEmpty(text))
        {
            return text;
        }

        var builder = new StringBuilder();
        builder.Append("\x1b[0");
        if (bold)
        {
            builder.Append(";1");
        }

        if (color is not null)
        {
            builder.Append(';').Append(ForegroundCode(color));
        }

        builder.Append('m').Append(text).Append("\x1b[0m");
        return builder.ToString();
    }

    private string EncodeCell(RenderCell cell)
    {
        if (cell.Glyph == " " && cell.Background is null)
        {
            return " ";
        }

        if (_capabilities.ColorDepth == ColorDepth.None)
        {
            return cell.Glyph;
        }

        var builder = new StringBuilder();
        builder.Append("\x1b[0");
        if (cell.Bold)
        {
            builder.Append(";1");
        }

        builder.Append(';').Append(ForegroundCode(cell.Foreground));
        if (cell.Background is not null)
        {
            builder.Append(';').Append(BackgroundCode(cell.Background));
        }

        builder.Append('m').Append(cell.Glyph);
        return builder.ToString();
    }

    private List<string> BuildPanelLines(HudModel hud, int panelWidth)
    {
        var lines = new List<string>
        {
            Colorize(FitPlain($"Stopnja {hud.LevelNumber}/{hud.TotalLevels}", panelWidth), AnsiTheme.TitleColor, bold: true),
            Colorize(FitPlain(hud.LevelName, panelWidth), AnsiTheme.PanelColor),
            string.Empty,
            Colorize(FitPlain($"Jabolka: {hud.ApplesEaten}/{hud.ApplesToWin}", panelWidth), AnsiTheme.TextColor),
            Colorize(FitPlain($"Točke: {hud.Score}", panelWidth), AnsiTheme.TextColor),
            Colorize(FitPlain($"Najbolje: {(hud.BestScore.HasValue ? hud.BestScore.Value.ToString(CultureInfo.InvariantCulture) : "—")}", panelWidth), AnsiTheme.TextColor),
            Colorize(FitPlain($"Skin: {hud.SkinName}", panelWidth), AnsiTheme.AccentColor),
        };

        if (!string.IsNullOrWhiteSpace(hud.VentStatus))
        {
            lines.Add(Colorize(FitPlain($"Odprtine: {hud.VentStatus}", panelWidth), AnsiTheme.WarningColor));
        }

        if (!string.IsNullOrWhiteSpace(hud.DragonStatus))
        {
            lines.Add(Colorize(FitPlain($"Zmaj: {hud.DragonStatus}", panelWidth), AnsiTheme.ErrorColor));
        }

        if (hud.FogEnabled)
        {
            lines.Add(Colorize(FitPlain("Megla: aktivna", panelWidth), AnsiTheme.MutedColor));
        }

        if (hud.Paused)
        {
            lines.Add(Colorize(FitPlain("PAVZA - P za nadaljevanje", panelWidth), AnsiTheme.SelectedColor, bold: true));
        }

        if (hud.IsGameOver)
        {
            lines.Add(Colorize(FitPlain("KONEC IGRE", panelWidth), AnsiTheme.ErrorColor, bold: true));
            lines.Add(Colorize(FitPlain($"Vzrok: {HudModel.DescribeDeathCause(hud.DeathCause)}", panelWidth), AnsiTheme.ErrorColor));
            lines.Add(Colorize(FitPlain("R: ponovni zagon  Esc: meni", panelWidth), AnsiTheme.TextColor));
        }

        if (!string.IsNullOrWhiteSpace(hud.Notice))
        {
            lines.Add(Colorize(FitPlain(hud.Notice, panelWidth), AnsiTheme.WarningColor));
        }

        return lines;
    }

    private string ForegroundCode(string hex)
    {
        return _capabilities.ColorDepth switch
        {
            ColorDepth.TrueColor => $"38;2;{ParseHexTriplet(hex).R};{ParseHexTriplet(hex).G};{ParseHexTriplet(hex).B}",
            ColorDepth.Ansi256 => $"38;5;{ToXterm256(hex)}",
            ColorDepth.Ansi16 => $"38;5;{ToAnsi16(hex)}",
            _ => string.Empty,
        };
    }

    private string BackgroundCode(string hex)
    {
        return _capabilities.ColorDepth switch
        {
            ColorDepth.TrueColor => $"48;2;{ParseHexTriplet(hex).R};{ParseHexTriplet(hex).G};{ParseHexTriplet(hex).B}",
            ColorDepth.Ansi256 => $"48;5;{ToXterm256(hex)}",
            ColorDepth.Ansi16 => $"48;5;{ToAnsi16(hex)}",
            _ => string.Empty,
        };
    }

    public static string ToTrueColorForeground(string hex)
    {
        var (r, g, b) = ParseHexTriplet(hex);
        return $"38;2;{r};{g};{b}";
    }

    public static string ToTrueColorBackground(string hex)
    {
        var (r, g, b) = ParseHexTriplet(hex);
        return $"48;2;{r};{g};{b}";
    }

    public static int ToXterm256(string hex)
    {
        var (r, g, b) = ParseHexTriplet(hex);
        var best = 16;
        var bestDistance = int.MaxValue;
        for (var i = 16; i < Xterm256Palette.Length; i++)
        {
            var (pr, pg, pb) = Xterm256Palette[i];
            var distance = DistanceSquared(r, g, b, pr, pg, pb);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }

        return best;
    }

    public static int ToAnsi16(string hex)
    {
        var (r, g, b) = ParseHexTriplet(hex);
        var best = 7;
        var bestDistance = int.MaxValue;
        for (var i = 0; i < Basic16Palette.Length; i++)
        {
            var (pr, pg, pb) = Basic16Palette[i];
            var distance = DistanceSquared(r, g, b, pr, pg, pb);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }

        return best;
    }

    private static int DistanceSquared(int r, int g, int b, int pr, int pg, int pb)
    {
        var dr = r - pr;
        var dg = g - pg;
        var db = b - pb;
        return dr * dr + dg * dg + db * db;
    }

    private static (int R, int G, int B)[] BuildXterm256Palette()
    {
        var palette = new (int R, int G, int B)[256];
        for (var i = 0; i < 16; i++)
        {
            palette[i] = ParseHexTriplet(Ansi16Colors[i]);
        }

        for (var ri = 0; ri < 6; ri++)
        {
            for (var gi = 0; gi < 6; gi++)
            {
                for (var bi = 0; bi < 6; bi++)
                {
                    var index = 16 + 36 * ri + 6 * gi + bi;
                    palette[index] = (CubeLevels[ri], CubeLevels[gi], CubeLevels[bi]);
                }
            }
        }

        for (var i = 0; i < 24; i++)
        {
            var value = 8 + 10 * i;
            palette[232 + i] = (value, value, value);
        }

        return palette;
    }

    private static (int R, int G, int B) ParseHexTriplet(string hex)
    {
        if (!SkinPalette.IsValidHex(hex))
        {
            throw new FormatException($"Barva '{hex}' ni v obliki #RRGGBB.");
        }

        return (
            int.Parse(hex.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
            int.Parse(hex.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
            int.Parse(hex.AsSpan(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
    }

    private static string FitPlain(string text, int width)
    {
        if (width <= 0)
        {
            return string.Empty;
        }

        if (text.Length == width)
        {
            return text;
        }

        if (text.Length > width)
        {
            return text[..width];
        }

        return text + new string(' ', width - text.Length);
    }

    private static string PadVisible(string styledText, int width)
    {
        // Styled text is already padded before colorizing; an empty panel line is plain spaces.
        if (styledText.Length == 0)
        {
            return new string(' ', width);
        }

        return styledText;
    }

    private static string Repeat(string value, int count)
    {
        if (count <= 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length * count);
        for (var i = 0; i < count; i++)
        {
            builder.Append(value);
        }

        return builder.ToString();
    }
}
