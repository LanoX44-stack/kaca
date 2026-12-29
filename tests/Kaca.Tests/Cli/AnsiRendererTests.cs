using System.Text;
using System.Text.RegularExpressions;
using Kaca.Cli.Rendering;
using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Random;
using Kaca.Core.Rendering;
using Kaca.Core.Skins;

namespace Kaca.Tests.Cli;

public sealed class AnsiRendererTests
{
    private static ConsoleCapabilities Caps(
        Dictionary<string, string?> env,
        bool asciiFlag = false,
        bool redirected = false,
        int width = 100,
        int height = 32)
    {
        return ConsoleCapabilities.FromEnvironment(
            asciiFlag,
            name => env.TryGetValue(name, out var value) ? value : null,
            redirected,
            width,
            height);
    }

    [Fact]
    public void ZaznavanjeBarvnihZmoznosti()
    {
        var trueColor = Caps(new()
        {
            ["COLORTERM"] = "truecolor",
            ["TERM"] = "xterm-256color",
        });
        Assert.Equal(ColorDepth.TrueColor, trueColor.ColorDepth);
        Assert.False(trueColor.AsciiMode);
        Assert.True(trueColor.UseAnsi);

        var ansi256 = Caps(new() { ["TERM"] = "xterm-256color" });
        Assert.Equal(ColorDepth.Ansi256, ansi256.ColorDepth);

        var ansi16 = Caps(new() { ["TERM"] = "xterm" });
        Assert.Equal(ColorDepth.Ansi16, ansi16.ColorDepth);

        var dumb = Caps(new() { ["TERM"] = "dumb" });
        Assert.Equal(ColorDepth.None, dumb.ColorDepth);
        Assert.False(dumb.UseAnsi);

        var noColor = Caps(new() { ["TERM"] = "xterm-256color", ["NO_COLOR"] = "1" });
        Assert.Equal(ColorDepth.None, noColor.ColorDepth);

        var redirected = Caps(
            new() { ["COLORTERM"] = "truecolor", ["TERM"] = "xterm-256color" },
            redirected: true);
        Assert.Equal(ColorDepth.None, redirected.ColorDepth);
        Assert.False(redirected.UseAnsi);
        Assert.True(redirected.IsOutputRedirected);

        Assert.True(Caps(new() { ["TERM"] = "xterm" }, asciiFlag: true).AsciiMode);
        Assert.True(Caps(new() { ["TERM"] = "xterm", ["KACA_ASCII"] = "1" }).AsciiMode);
        Assert.False(Caps(new() { ["TERM"] = "xterm", ["KACA_ASCII"] = "0" }).AsciiMode);
    }

    [Fact]
    public void PretvorbaBarve_VseGlobine()
    {
        Assert.Equal("38;2;255;212;71", AnsiRenderer.ToTrueColorForeground("#FFD447"));
        Assert.Equal("48;2;255;212;71", AnsiRenderer.ToTrueColorBackground("#FFD447"));
        Assert.Equal(221, AnsiRenderer.ToXterm256("#FFD447"));
        Assert.Equal(11, AnsiRenderer.ToAnsi16("#FFD447"));
        Assert.Equal(16, AnsiRenderer.ToXterm256("#000000"));
        Assert.Equal(231, AnsiRenderer.ToXterm256("#FFFFFF"));
        Assert.Equal(0, AnsiRenderer.ToAnsi16("#000000"));
        Assert.Equal(15, AnsiRenderer.ToAnsi16("#FFFFFF"));
    }

    [Fact]
    public void RenderFrame_UporabiBarvniNacin()
    {
        var (buffer, hud) = BuildLevel9();
        var skin = SkinCatalog.GetById("skin-zlata");

        var trueColor = new AnsiRenderer(new StringWriter(), Caps(
            new() { ["COLORTERM"] = "truecolor", ["TERM"] = "xterm-256color" }));
        Assert.Contains("38;2;255;212;71", trueColor.RenderFrame(buffer, hud));

        var ansi256 = new AnsiRenderer(new StringWriter(), Caps(
            new() { ["TERM"] = "xterm-256color" }));
        Assert.Contains("38;5;221", ansi256.RenderFrame(buffer, hud));

        var ansi16 = new AnsiRenderer(new StringWriter(), Caps(
            new() { ["TERM"] = "xterm" }));
        Assert.Contains("38;5;11", ansi16.RenderFrame(buffer, hud));

        var none = new AnsiRenderer(new StringWriter(), Caps(
            new() { ["TERM"] = "xterm", ["NO_COLOR"] = "1" }));
        var plain = none.RenderFrame(buffer, hud);
        Assert.DoesNotContain("\x1b[", plain);
        Assert.Equal("#FFD447", skin.Palette.Head);
    }

    [Fact]
    public void ZaslonStopnje9_VsebujeVseElementeInSePrilega64x24()
    {
        var (buffer, hud) = BuildLevel9();
        var renderer = new AnsiRenderer(new StringWriter(), Caps(new() { ["TERM"] = "dumb" }));
        var frame = renderer.RenderFrame(buffer, hud);

        Assert.Contains("Stopnja 9/9", frame);
        Assert.Contains("Zmajev prestol", frame);
        Assert.Contains("Jabolka: 0/16", frame);
        Assert.Contains("Točke: 0", frame);
        Assert.Contains("Najbolje: 1200", frame);
        Assert.Contains("Skin: Zlata", frame);
        Assert.Contains("Odprtine: mirno (19)", frame);
        Assert.Contains("Zmaj: aktiven", frame);
        Assert.Contains("P: pavza", frame);
        Assert.Contains("Esc: meni", frame);
        Assert.Contains("Q: izhod", frame);

        var lines = frame.Split(Environment.NewLine);
        Assert.InRange(lines.Length, 1, 24);
        Assert.All(lines, line => Assert.True(line.Length <= 64, $"Vrstica je dolga {line.Length}: {line}"));
        Assert.StartsWith("┌" + new string('─', 20) + "┐", lines[0]);
        Assert.StartsWith("└" + new string('─', 20) + "┘", lines[21]);
        Assert.Equal(24, lines.Length);
    }

    [Fact]
    public void BarvniZaslon_SePrilega64x24PoOdstranitviAnsi()
    {
        var (buffer, hud) = BuildLevel9();
        var renderer = new AnsiRenderer(new StringWriter(), Caps(
            new() { ["COLORTERM"] = "truecolor", ["TERM"] = "xterm-256color" }));
        var frame = renderer.RenderFrame(buffer, hud);
        Assert.Contains("\x1b[", frame);

        var visible = Regex.Replace(frame, "\x1b\\[[0-9;?]*[A-Za-z]", string.Empty);
        var lines = visible.Split(Environment.NewLine);
        Assert.InRange(lines.Length, 1, 24);
        Assert.All(lines, line => Assert.True(line.Length <= 64, $"Vidna vrstica je dolga {line.Length}: {line}"));
    }

    [Fact]
    public void Draw_JeEnSamKlicPisanjaInBreziCiscenjaZaslona()
    {
        var writer = new CountingWriter();
        var renderer = new AnsiRenderer(writer, Caps(new() { ["TERM"] = "xterm-256color" }));
        var (buffer, hud) = BuildLevel9();

        Assert.Equal(RenderResult.Ok, renderer.Draw(buffer, hud));
        Assert.Equal(RenderResult.Ok, renderer.Draw(buffer, hud));

        Assert.Equal(2, writer.WriteCount);
        Assert.Equal(2, writer.Writes.Count);
        Assert.DoesNotContain("\x1b[2J", writer.Writes[0]);
        Assert.StartsWith("\x1b[H", writer.Writes[0]);
    }

    [Fact]
    public void EnterInLeave_SkrijetaInObnovitaKurzor()
    {
        var writer = new CountingWriter();
        var renderer = new AnsiRenderer(writer, Caps(new() { ["TERM"] = "xterm-256color" }));

        renderer.Enter();
        Assert.Contains("\x1b[?25l", writer.ToString());
        Assert.Contains("\x1b[?1049h", writer.ToString());

        renderer.Leave();
        Assert.Contains("\x1b[?25h", writer.ToString());
        Assert.Contains("\x1b[0m", writer.ToString());
        Assert.Contains("\x1b[?1049l", writer.ToString());
    }

    [Fact]
    public void PreusmerjenIzhod_NeVsebujeAnsiSekvenc()
    {
        var writer = new CountingWriter();
        var caps = Caps(
            new() { ["COLORTERM"] = "truecolor", ["TERM"] = "xterm-256color" },
            redirected: true);
        var renderer = new AnsiRenderer(writer, caps);
        var (buffer, hud) = BuildLevel9();

        renderer.Enter();
        Assert.Equal(RenderResult.Ok, renderer.Draw(buffer, hud));
        renderer.Leave();

        var output = writer.ToString();
        Assert.DoesNotContain('\x1b', output);
        Assert.Contains("Stopnja 9/9", output);
        Assert.Contains("Zmajev prestol", output);
        Assert.True(writer.WriteCount >= 1);
    }

    [Theory]
    [InlineData(63, 24)]
    [InlineData(64, 23)]
    public void PremajhnoOkno_VrneTooSmallInIzriseSamoOpozorilo(int width, int height)
    {
        var writer = new CountingWriter();
        var caps = Caps(new() { ["TERM"] = "dumb" }, width: width, height: height);
        var renderer = new AnsiRenderer(writer, caps);
        var (buffer, hud) = BuildLevel9();

        var result = renderer.Draw(buffer, hud);

        Assert.Equal(RenderResult.TooSmall, result);
        Assert.Equal(AnsiRenderer.TooSmallMessage, writer.ToString().TrimEnd('\r', '\n'));
        Assert.Equal(1, writer.WriteCount);
        Assert.DoesNotContain("Stopnja", writer.ToString());
        Assert.DoesNotContain("─", writer.ToString());
    }

    [Fact]
    public void NajmanjsaDovoljenaVelikost_JeSeSprejemljiva()
    {
        var writer = new CountingWriter();
        var caps = Caps(new() { ["TERM"] = "dumb" }, width: 64, height: 24);
        var renderer = new AnsiRenderer(writer, caps);
        var (buffer, hud) = BuildLevel9();

        Assert.Equal(RenderResult.Ok, renderer.Draw(buffer, hud));
        Assert.Contains("Stopnja 9/9", writer.ToString());
    }

    [Fact]
    public void AsciiNacin_UporabljaAsciiOkvir()
    {
        var (buffer, hud) = BuildLevel9(ascii: true);
        var caps = Caps(new() { ["TERM"] = "xterm" }, asciiFlag: true);
        var renderer = new AnsiRenderer(new StringWriter(), caps);
        var frame = renderer.RenderFrame(buffer, hud);

        Assert.True(renderer.Theme.IsAscii);
        Assert.Contains("+", frame);
        Assert.Contains("-", frame);
        Assert.Contains("@", frame);
        Assert.Contains("Zmaj: aktiven", frame);
        Assert.DoesNotContain("┌", frame);
        Assert.DoesNotContain("─", frame);
    }

    [Fact]
    public void HudModel_OpiseNevarnostiMegloInPavzo()
    {
        var (buffer, hud) = BuildLevel9();
        Assert.Equal("mirno (19)", hud.VentStatus);
        Assert.Equal("aktiven", hud.DragonStatus);
        Assert.False(hud.Paused);
        Assert.False(hud.FogEnabled);
        Assert.NotNull(buffer);

        var paused = hud with { Paused = true };
        var renderer = new AnsiRenderer(new StringWriter(), Caps(new() { ["TERM"] = "dumb" }));
        var frame = renderer.RenderFrame(buffer, paused);
        Assert.Contains("PAVZA", frame);
    }

    private static (RenderBuffer Buffer, HudModel Hud) BuildLevel9(bool ascii = false)
    {
        var definition = LevelCatalog.Get(9);
        var layout = LevelBuilder.Build(definition);
        var engine = new GameEngine(definition, layout, new SeededRandomSource(1));
        var skin = SkinCatalog.GetById("skin-zlata");
        var snapshot = engine.Snapshot;
        var buffer = RenderBuffer.FromSnapshot(snapshot, skin, new RenderOptions(ascii));
        var hud = HudModel.FromSnapshot(snapshot, skin, bestScore: 1200);
        return (buffer, hud);
    }

    private sealed class CountingWriter : StringWriter
    {
        public int WriteCount { get; private set; }

        public List<string> Writes { get; } = [];

        public override void Write(string? value)
        {
            WriteCount++;
            Writes.Add(value ?? string.Empty);
            base.Write(value);
        }
    }
}
