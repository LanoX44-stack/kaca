using System.Globalization;
using Kaca.Core.Skins;

namespace Kaca.Core.Rendering;

/// <summary>Barvni odtenek ene celice kače po učinku skina.</summary>
public sealed record SkinColors(string Foreground, string? Background = null, bool Bold = false);

/// <summary>
/// Čisto vizualne barvne odločitve skinov. Vse so deterministične in odvisne le od palete,
/// položaja segmenta ter ticka; ne uporabljajo ure ali naključja.
/// </summary>
public static class SkinEffectPainter
{
    private const string CrownGold = "#FFD447";
    private const string ErmineIvory = "#FFFBEB";
    private const string DarkPanelBackground = "#1F2937";

    public static SkinColors Head(SkinDefinition skin, int tick)
    {
        ArgumentNullException.ThrowIfNull(skin);
        var palette = skin.Palette;

        return skin.Effect switch
        {
            SkinEffect.None => new SkinColors(palette.Head),
            SkinEffect.Sheen => new SkinColors(palette.Head),
            SkinEffect.Glint => new SkinColors(Lighten(palette.Head, 0.12), null, Bold: true),
            SkinEffect.Pulse => new SkinColors(AdjustBrightness(palette.Head, PulseFactor(tick))),
            SkinEffect.Sparkle => new SkinColors(palette.Head),
            SkinEffect.Crown => new SkinColors(palette.Accent, null, Bold: tick % 4 == 0),
            SkinEffect.Ermine => new SkinColors(CrownGold, DarkPanelBackground, Bold: true),
            SkinEffect.Aurora => new SkinColors("#FFFFFF", CrownGold, Bold: true),
            _ => new SkinColors(palette.Head),
        };
    }

    public static SkinColors Body(SkinDefinition skin, int bodyOrdinal, int bodyCount, int tick)
    {
        ArgumentNullException.ThrowIfNull(skin);
        ArgumentOutOfRangeException.ThrowIfLessThan(bodyOrdinal, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(bodyCount, 1);

        var palette = skin.Palette;
        var baseColor = Gradient(palette.Body, palette.BodyAlt, bodyOrdinal, bodyCount);

        switch (skin.Effect)
        {
            case SkinEffect.None:
                return new SkinColors(baseColor);

            case SkinEffect.Sheen:
                return new SkinColors(bodyOrdinal % 3 == 0 ? palette.Accent : baseColor);

            case SkinEffect.Glint:
                return new SkinColors(bodyOrdinal % 4 == 0 ? palette.Accent : baseColor);

            case SkinEffect.Pulse:
                return new SkinColors(AdjustBrightness(baseColor, PulseFactor(tick)));

            case SkinEffect.Sparkle:
                return new SkinColors(baseColor);

            case SkinEffect.Crown:
                return new SkinColors(bodyOrdinal % 4 == 0 ? palette.Accent : baseColor);

            case SkinEffect.Ermine:
                return new SkinColors(
                    bodyOrdinal % 3 == 0 ? ErmineIvory : baseColor,
                    DarkPanelBackground);

            case SkinEffect.Aurora:
                var aurora = palette.AuroraColors;
                if (aurora.Length == 0)
                {
                    return new SkinColors(baseColor);
                }

                var shift = tick / 4;
                var index = ((bodyOrdinal - 1 + shift) % aurora.Length + aurora.Length) % aurora.Length;
                return new SkinColors(aurora[index]);

            default:
                return new SkinColors(baseColor);
        }
    }

    public static bool SupportsTrailSparkles(SkinDefinition skin)
    {
        ArgumentNullException.ThrowIfNull(skin);
        return skin.Effect is SkinEffect.Sparkle or SkinEffect.Aurora;
    }

    public static string SparkleColor(SkinDefinition skin)
    {
        ArgumentNullException.ThrowIfNull(skin);
        return skin.Palette.Accent;
    }

    public static string Gradient(string from, string to, int ordinal, int count)
    {
        var t = count <= 1 ? 0d : (double)(ordinal - 1) / (count - 1);
        return InterpolateHex(from, to, t);
    }

    public static string InterpolateHex(string from, string to, double t)
    {
        var (r1, g1, b1) = ParseHex(from);
        var (r2, g2, b2) = ParseHex(to);
        t = Math.Clamp(t, 0d, 1d);
        var r = (int)Math.Round(r1 + (r2 - r1) * t, MidpointRounding.AwayFromZero);
        var g = (int)Math.Round(g1 + (g2 - g1) * t, MidpointRounding.AwayFromZero);
        var b = (int)Math.Round(b1 + (b2 - b1) * t, MidpointRounding.AwayFromZero);
        return FormatHex(r, g, b);
    }

    public static string AdjustBrightness(string hex, double factor)
    {
        var (r, g, b) = ParseHex(hex);
        factor = Math.Clamp(factor, 0d, 2d);
        return FormatHex(
            (int)Math.Round(r * factor, MidpointRounding.AwayFromZero),
            (int)Math.Round(g * factor, MidpointRounding.AwayFromZero),
            (int)Math.Round(b * factor, MidpointRounding.AwayFromZero));
    }

    public static string Lighten(string hex, double amount) => AdjustBrightness(hex, 1d + amount);

    public static string Dim(string hex) => AdjustBrightness(hex, 0.45d);

    private static double PulseFactor(int tick) => 0.8d + 0.2d * Math.Sin(tick / 4d);

    private static (int R, int G, int B) ParseHex(string hex)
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

    private static string FormatHex(int r, int g, int b)
    {
        r = Math.Clamp(r, 0, 255);
        g = Math.Clamp(g, 0, 255);
        b = Math.Clamp(b, 0, 255);
        return string.Create(CultureInfo.InvariantCulture, $"#{r:X2}{g:X2}{b:X2}");
    }
}
