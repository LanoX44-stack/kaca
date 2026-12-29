using Kaca.Cli.App;
using Kaca.Cli.Input;
using Kaca.Cli.Rendering;
using Kaca.Core.Storage;

namespace Kaca.Cli;

/// <summary>Razčlenjeni ukazi programa.</summary>
public sealed record CommandLineOptions(bool Ascii, int? Seed);

/// <summary>Rezultat razčlenitve argumentov.</summary>
public sealed record ArgumentParseResult(
    int ExitCode,
    CommandLineOptions? Options,
    string? Output,
    string? Error,
    bool IsHelp);

/// <summary>Vstopna točka terminalske igre Kača: Kraljevska pot.</summary>
public static class Program
{
    public const string Usage =
        """
        Uporaba: kaca [--ascii] [--seed <n>] [--help]

          --ascii       uporabi ASCII glife in okvirje (enako kot KACA_ASCII=1)
          --seed <n>    celo število kot seme za postavitev jabolk
          --help        izpiše to pomoč in konča

        Tipke: puščice ali W/A/S/D premik, P pavza, R ponovni zagon,
               Esc vrnitev v meni, Enter potrditev, Q izhod.
        """;

    public static int Main(string[] args)
    {
        var parsed = ParseArguments(args);
        if (parsed.IsHelp)
        {
            Console.Out.WriteLine(parsed.Output);
            return 0;
        }

        if (parsed.Options is null)
        {
            Console.Error.WriteLine(parsed.Error);
            return parsed.ExitCode;
        }

        var capabilities = ConsoleCapabilities.Detect(parsed.Options.Ascii);
        using var input = new ConsoleInputSource();
        var renderer = new AnsiRenderer(Console.Out, capabilities);
        var store = new JsonProgressStore();
        var host = new AppHost(
            store,
            input,
            renderer,
            new AppHostOptions
            {
                AsciiMode = capabilities.AsciiMode,
                Seed = parsed.Options.Seed,
            });

        try
        {
            return host.RunAsync().GetAwaiter().GetResult();
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Napaka: {exception.Message}");
            return 1;
        }
    }

    public static ArgumentParseResult ParseArguments(
        string[] args,
        Func<string, string?>? getEnvironmentVariable = null)
    {
        ArgumentNullException.ThrowIfNull(args);
        var environment = getEnvironmentVariable ?? Environment.GetEnvironmentVariable;

        foreach (var argument in args)
        {
            if (string.Equals(argument, "--help", StringComparison.Ordinal)
                || string.Equals(argument, "-h", StringComparison.Ordinal))
            {
                return new ArgumentParseResult(0, null, Usage, null, IsHelp: true);
            }
        }

        var ascii = string.Equals(environment("KACA_ASCII")?.Trim(), "1", StringComparison.Ordinal);
        int? seed = null;
        for (var index = 0; index < args.Length; index++)
        {
            var argument = args[index];
            if (string.Equals(argument, "--ascii", StringComparison.Ordinal))
            {
                ascii = true;
                continue;
            }

            if (string.Equals(argument, "--seed", StringComparison.Ordinal))
            {
                if (index + 1 >= args.Length)
                {
                    return Error("Argument --seed potrebuje celo število.");
                }

                index++;
                if (!int.TryParse(args[index], out var parsedSeed))
                {
                    return Error($"Neveljavno seme '{args[index]}'. Pričakovano je celo število.");
                }

                seed = parsedSeed;
                continue;
            }

            if (argument.StartsWith("--seed=", StringComparison.Ordinal))
            {
                var value = argument["--seed=".Length..];
                if (!int.TryParse(value, out var parsedSeed))
                {
                    return Error($"Neveljavno seme '{value}'. Pričakovano je celo število.");
                }

                seed = parsedSeed;
                continue;
            }

            return Error($"Neznan argument: {argument}");
        }

        return new ArgumentParseResult(0, new CommandLineOptions(ascii, seed), null, null, IsHelp: false);
    }

    private static ArgumentParseResult Error(string message)
    {
        return new ArgumentParseResult(2, null, null, message, IsHelp: false);
    }
}
