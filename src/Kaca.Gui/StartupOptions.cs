namespace Kaca.Gui;

/// <summary>Razčlenjeni zagonski argumenti grafične različice.</summary>
public sealed class StartupOptions
{
    public const string Usage =
        """
        Uporaba: Kaca.Gui [--windowed] [--demo <zaslon>] [--help]

          (brez argumentov)   celozaslonska grafična igra
          --windowed          začni v oknu (za razvoj in preizkušanje)
          --demo <zaslon>     razvojni predogled: main, levels, skins, howto, reset,
                              game:<1-9>, complete:<1-9>, final (ne shranjuje profila)
          --help              izpiše to pomoč

        Tipke: puščice ali W/A/S/D, Enter, P pavza, R ponovni zagon,
               Esc nazaj, Q izhod, F11 celoten zaslon.
        """;

    public static StartupOptions Current { get; set; } = new();

    public bool Windowed { get; init; }

    public string? Demo { get; init; }

    public bool ShowHelp { get; init; }

    public static StartupOptions Parse(string[] args)
    {
        var windowed = false;
        string? demo = null;
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (arg is "--help" or "-h")
            {
                return new StartupOptions { ShowHelp = true };
            }

            if (arg == "--windowed")
            {
                windowed = true;
                continue;
            }

            if (arg == "--demo" && i + 1 < args.Length)
            {
                demo = args[++i];
                continue;
            }

            if (arg.StartsWith("--demo=", StringComparison.Ordinal))
            {
                demo = arg["--demo=".Length..];
            }
        }

        return new StartupOptions { Windowed = windowed, Demo = demo };
    }
}
