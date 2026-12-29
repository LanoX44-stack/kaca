using System.Collections.Immutable;
using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Mechanics;
using Kaca.Core.Skins;

namespace Kaca.Core.Rendering;

/// <summary>Nastavitve izrisa, neodvisne od terminala.</summary>
public sealed record RenderOptions
{
    public static RenderOptions Default { get; } = new();

    public RenderOptions()
    {
    }

    public RenderOptions(bool asciiMode)
    {
        AsciiMode = asciiMode;
    }

    public bool AsciiMode { get; init; }

    public bool Ascii
    {
        get => AsciiMode;
        init => AsciiMode = value;
    }
}

/// <summary>
/// Abstraktni model slike mreže. Je edini vmesnik med pravili igre in terminalom;
/// vsebuje samo glife, barve in vidnost, nikoli ANSI sekvenc.
/// </summary>
public sealed class RenderBuffer : IEquatable<RenderBuffer>
{
    public const string AppleColor = "#EF4444";
    public const string RockColor = "#64748B";
    public const string IceColor = "#7DD3FC";
    public const string GuardColor = "#F97316";
    public const string DragonHeadColor = "#EF4444";
    public const string DragonBodyColor = "#B91C1C";
    public const string PortalAColor = "#38BDF8";
    public const string PortalBColor = "#F472B6";
    public const string PortalOtherColor = "#A78BFA";
    public const string VentCalmColor = "#94A3B8";
    public const string VentWarningColor = "#F59E0B";
    public const string VentEruptionColor = "#EF4444";

    private RenderBuffer(int width, int height, ImmutableArray<RenderCell> cells, bool asciiMode)
    {
        Width = width;
        Height = height;
        Cells = cells;
        AsciiMode = asciiMode;
    }

    public int Width { get; }

    public int Height { get; }

    public ImmutableArray<RenderCell> Cells { get; }

    public bool AsciiMode { get; }

    public RenderCell this[int x, int y] => Cells[y * Width + x];

    public RenderCell this[Position position] => this[position.X, position.Y];

    public static RenderBuffer FromSnapshot(
        GameSnapshot snapshot,
        SkinDefinition skin,
        RenderOptions? options = null,
        IReadOnlyList<TrailSparkle>? trailSparkles = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(skin);

        options ??= RenderOptions.Default;
        var glyphs = GlyphSet.ForMode(options.AsciiMode);
        var definition = snapshot.Definition;
        var layout = snapshot.Layout;
        var width = definition.Width;
        var height = definition.Height;

        var cells = new RenderCell[width * height];
        var fogEnabled = definition.Mechanics.Fog;
        var head = snapshot.Head;
        var portalByCell = BuildPortalMap(layout.Portals);
        var guardPositions = snapshot.Guards.Select(g => g.Position).ToHashSet();
        var dragonSegments = snapshot.Dragon.Segments;
        var dragonHead = dragonSegments.IsDefaultOrEmpty ? (Position?)null : dragonSegments[0];
        var dragonBody = dragonSegments.IsDefaultOrEmpty
            ? new HashSet<Position>()
            : dragonSegments.Skip(1).ToHashSet();

        var activeSparkles = new HashSet<Position>();
        if (trailSparkles is not null && SkinEffectPainter.SupportsTrailSparkles(skin))
        {
            foreach (var sparkle in trailSparkles)
            {
                if (sparkle.ExpiresAtTick > snapshot.Tick)
                {
                    activeSparkles.Add(sparkle.Position);
                }
            }
        }

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var position = new Position(x, y);
                var cellVisibility = FogOfWar.Classify(
                    position,
                    head,
                    snapshot.SeenStatic,
                    fogEnabled);
                cells[y * width + x] = cellVisibility switch
                {
                    CellVisibility.Hidden => new RenderCell(
                        " ",
                        RenderCell.EmptyForeground,
                        null,
                        false,
                        Visibility.Hidden),
                    CellVisibility.Remembered => RememberedCell(position, layout, glyphs),
                    _ => LitCell(position),
                };
            }
        }

        return new RenderBuffer(width, height, [.. cells], options.AsciiMode);

        RenderCell RememberedCell(Position position, LevelLayout levelLayout, GlyphSet glyphSet)
        {
            if (levelLayout.Rocks.Contains(position))
            {
                return new RenderCell(
                    glyphSet.Rock,
                    SkinEffectPainter.Dim(RockColor),
                    null,
                    false,
                    Visibility.Remembered);
            }

            return new RenderCell(
                " ",
                RenderCell.EmptyForeground,
                null,
                false,
                Visibility.Remembered);
        }

        RenderCell LitCell(Position position)
        {
            // Prioriteta od najnižje proti najvišji; kasnejša nastavitev prepiše prejšnjo.
            var cell = new RenderCell(glyphs.Empty);

            if (layout.Rocks.Contains(position))
            {
                cell = new RenderCell(glyphs.Rock, RockColor);
            }

            if (layout.IceTiles.Contains(position))
            {
                cell = new RenderCell(glyphs.Ice, IceColor);
            }

            if (activeSparkles.Contains(position))
            {
                cell = new RenderCell(
                    glyphs.Sparkle,
                    SkinEffectPainter.SparkleColor(skin),
                    null,
                    true);
            }

            if (layout.Vents.Contains(position))
            {
                cell = new RenderCell(
                    glyphs.Vent(snapshot.Tick),
                    VentColor(snapshot.Tick));
            }

            if (portalByCell.TryGetValue(position, out var portal))
            {
                cell = new RenderCell(
                    glyphs.Portal(portal.Label),
                    PortalColor(portal.Label));
            }

            if (guardPositions.Contains(position))
            {
                cell = new RenderCell(glyphs.Guard, GuardColor, null, true);
            }

            if (dragonBody.Contains(position))
            {
                cell = new RenderCell(glyphs.DragonBody, DragonBodyColor);
            }

            if (dragonHead == position)
            {
                cell = new RenderCell(glyphs.DragonHead, DragonHeadColor, null, true);
            }

            if (snapshot.Apple == position)
            {
                cell = new RenderCell(glyphs.Apple, AppleColor, null, true);
            }

            var snake = snapshot.Snake;
            if (!snake.IsDefaultOrEmpty)
            {
                var bodyCount = snake.Length - 1;
                for (var i = snake.Length - 1; i >= 1; i--)
                {
                    if (snake[i] == position)
                    {
                        var colors = SkinEffectPainter.Body(skin, i, bodyCount, snapshot.Tick);
                        cell = new RenderCell(
                            glyphs.SnakeBody(skin.BodyGlyph),
                            colors.Foreground,
                            colors.Background,
                            colors.Bold);
                    }
                }

                if (snake[0] == position)
                {
                    var colors = SkinEffectPainter.Head(skin, snapshot.Tick);
                    cell = new RenderCell(
                        glyphs.SnakeHead(skin.HeadGlyph),
                        colors.Foreground,
                        colors.Background,
                        colors.Bold);
                }
            }

            return cell;
        }
    }

    public static string PortalColor(char label) => label switch
    {
        'A' => PortalAColor,
        'B' => PortalBColor,
        _ => PortalOtherColor,
    };

    public static string VentColor(int tick) => FireVents.Phase(tick) switch
    {
        FireVentPhase.Warning => VentWarningColor,
        FireVentPhase.Eruption => VentEruptionColor,
        _ => VentCalmColor,
    };

    private static Dictionary<Position, PortalPair> BuildPortalMap(ImmutableArray<PortalPair> portals)
    {
        var map = new Dictionary<Position, PortalPair>();
        foreach (var portal in portals)
        {
            map[portal.A] = portal;
            map[portal.B] = portal;
        }

        return map;
    }

    public bool Equals(RenderBuffer? other)
    {
        return other is not null
            && Width == other.Width
            && Height == other.Height
            && AsciiMode == other.AsciiMode
            && Cells.SequenceEqual(other.Cells);
    }

    public override bool Equals(object? obj) => Equals(obj as RenderBuffer);

    public override int GetHashCode() => HashCode.Combine(Width, Height, AsciiMode, Cells.Length);
}
