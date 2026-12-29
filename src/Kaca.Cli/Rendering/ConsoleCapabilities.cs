namespace Kaca.Cli.Rendering;

/// <summary>Globina barv, ki jo podpira terminalski izhod.</summary>
public enum ColorDepth
{
    None = 0,
    Ansi16 = 1,
    Ansi256 = 2,
    TrueColor = 3,
}

/// <summary>Zaznane zmožnosti terminala in način izrisa.</summary>
public sealed record ConsoleCapabilities
{
    public const int MinWidth = 64;
    public const int MinHeight = 24;
    public const int RecommendedWidth = 100;
    public const int RecommendedHeight = 32;

    public ColorDepth ColorDepth { get; init; } = ColorDepth.None;

    public bool AsciiMode { get; init; }

    public bool IsOutputRedirected { get; init; }

    /// <summary>Ali je terminalu dovoljeno pošiljati nadzorne ANSI sekvence (kursor, čiščenje).</summary>
    public bool UseAnsi { get; init; }

    public int Width { get; init; } = RecommendedWidth;

    public int Height { get; init; } = RecommendedHeight;

    public bool SupportsColor => ColorDepth != ColorDepth.None;

    public bool IsTooSmall => Width < MinWidth || Height < MinHeight;

    public static ConsoleCapabilities Detect(bool asciiFlag = false)
    {
        var width = RecommendedWidth;
        var height = RecommendedHeight;
        var redirected = true;
        try
        {
            redirected = Console.IsOutputRedirected;
            if (!redirected)
            {
                width = Console.WindowWidth;
                height = Console.WindowHeight;
            }
        }
        catch (IOException)
        {
            redirected = true;
        }
        catch (PlatformNotSupportedException)
        {
            redirected = true;
        }

        if (width <= 0)
        {
            width = RecommendedWidth;
        }

        if (height <= 0)
        {
            height = RecommendedHeight;
        }

        return FromEnvironment(
            asciiFlag,
            Environment.GetEnvironmentVariable,
            redirected,
            width,
            height);
    }

    /// <summary>Čista detekcija iz okoljskih spremenljivk in podanih lastnosti terminala (za teste).</summary>
    public static ConsoleCapabilities FromEnvironment(
        bool asciiFlag,
        Func<string, string?> getEnvironmentVariable,
        bool isOutputRedirected,
        int width,
        int height)
    {
        ArgumentNullException.ThrowIfNull(getEnvironmentVariable);

        var noColor = !string.IsNullOrEmpty(getEnvironmentVariable("NO_COLOR"));
        var colorTerm = (getEnvironmentVariable("COLORTERM") ?? string.Empty).Trim();
        var term = (getEnvironmentVariable("TERM") ?? string.Empty).Trim();
        var asciiEnv = string.Equals(
            getEnvironmentVariable("KACA_ASCII")?.Trim(),
            "1",
            StringComparison.Ordinal);
        var dumb = term.Equals("dumb", StringComparison.OrdinalIgnoreCase);

        ColorDepth depth;
        if (isOutputRedirected || noColor || dumb || (term.Length == 0 && colorTerm.Length == 0))
        {
            depth = ColorDepth.None;
        }
        else if (colorTerm.Equals("truecolor", StringComparison.OrdinalIgnoreCase)
            || colorTerm.Equals("24bit", StringComparison.OrdinalIgnoreCase))
        {
            depth = ColorDepth.TrueColor;
        }
        else if (term.Contains("256color", StringComparison.OrdinalIgnoreCase))
        {
            depth = ColorDepth.Ansi256;
        }
        else if (term.Contains("color", StringComparison.OrdinalIgnoreCase)
            || term.StartsWith("xterm", StringComparison.OrdinalIgnoreCase)
            || term.StartsWith("screen", StringComparison.OrdinalIgnoreCase)
            || term.StartsWith("tmux", StringComparison.OrdinalIgnoreCase)
            || term.StartsWith("rxvt", StringComparison.OrdinalIgnoreCase)
            || term.StartsWith("vt", StringComparison.OrdinalIgnoreCase)
            || term.StartsWith("ansi", StringComparison.OrdinalIgnoreCase)
            || term.StartsWith("linux", StringComparison.OrdinalIgnoreCase))
        {
            depth = ColorDepth.Ansi16;
        }
        else
        {
            depth = ColorDepth.None;
        }

        var useAnsi = !isOutputRedirected && !dumb;
        return new ConsoleCapabilities
        {
            ColorDepth = depth,
            AsciiMode = asciiFlag || asciiEnv,
            IsOutputRedirected = isOutputRedirected,
            UseAnsi = useAnsi,
            Width = width,
            Height = height,
        };
    }
}
