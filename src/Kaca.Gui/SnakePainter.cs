using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Skins;

namespace Kaca.Gui;

/// <summary>
/// Izris kače in zmaja iz generiranih delov telesa (glava, ravno telo, ovinek, rep).
/// Podpira učinke skinov in predoglede v menijih.
/// </summary>
public static class SnakePainter
{
    public static void DrawBoardSnake(
        DrawingContext ctx,
        GuiAssets assets,
        GameSnapshot snapshot,
        SkinDefinition skin,
        Rect board,
        double cell,
        double time,
        Func<Position, bool>? visible = null)
    {
        var definition = snapshot.Definition;
        DrawChain(
            ctx,
            assets,
            skin.Id,
            snapshot.Snake,
            definition.Width,
            definition.Height,
            definition.Edge == EdgeBehavior.Wrap,
            Direction.Right,
            board,
            cell,
            time,
            skin,
            visible,
            isDragon: false,
            showTongue: true);
    }

    public static void DrawBoardDragon(
        DrawingContext ctx,
        GuiAssets assets,
        GameSnapshot snapshot,
        Rect board,
        double cell,
        Func<Position, bool>? visible = null)
    {
        if (!snapshot.Dragon.IsPresent)
        {
            return;
        }

        var definition = snapshot.Definition;
        DrawChain(
            ctx,
            assets,
            "dragon",
            snapshot.Dragon.Segments,
            definition.Width,
            definition.Height,
            definition.Edge == EdgeBehavior.Wrap,
            snapshot.Dragon.Direction,
            board,
            cell,
            0,
            null,
            visible,
            isDragon: true,
            showTongue: false);
    }

    /// <summary>Vrne pot kače v obliki črke S, od glave proti repu, za predogled skina.</summary>
    public static List<Position> BuildPreviewPath(int columns = 8, int rows = 4)
    {
        var path = new List<Position>(columns * rows);
        for (var row = 0; row < rows; row++)
        {
            if (row % 2 == 0)
            {
                for (var x = 0; x < columns; x++)
                {
                    path.Add(new Position(x, row));
                }
            }
            else
            {
                for (var x = columns - 1; x >= 0; x--)
                {
                    path.Add(new Position(x, row));
                }
            }
        }

        path.Reverse();
        return path;
    }

    public static void DrawPreview(
        DrawingContext ctx,
        GuiAssets assets,
        SkinDefinition skin,
        Rect area,
        double time,
        int columns = 8,
        int rows = 4)
    {
        ArgumentNullException.ThrowIfNull(skin);
        var path = BuildPreviewPath(columns, rows);
        var cell = Math.Min(area.Width / (columns + 1.0), area.Height / rows);
        var boardWidth = columns * cell;
        var boardHeight = rows * cell;
        var board = new Rect(
            area.X + (area.Width - boardWidth) / 2,
            area.Y + (area.Height - boardHeight) / 2,
            boardWidth,
            boardHeight);
        DrawChain(
            ctx,
            assets,
            skin.Id,
            path,
            columns,
            rows,
            wrap: false,
            Direction.Right,
            board,
            cell,
            time,
            skin,
            null,
            isDragon: false,
            showTongue: true);
    }

    public static void DrawHeadIcon(
        DrawingContext ctx,
        GuiAssets assets,
        SkinDefinition skin,
        double cx,
        double cy,
        double size,
        double angle = 0)
    {
        var bitmap = assets.Snake(skin.Id, "head");
        DrawSprite(ctx, bitmap, cx, cy, size, angle);
    }

    private static void DrawChain(
        DrawingContext ctx,
        GuiAssets assets,
        string spriteId,
        IReadOnlyList<Position> segments,
        int width,
        int height,
        bool wrap,
        Direction fallbackDirection,
        Rect board,
        double cell,
        double time,
        SkinDefinition? skin,
        Func<Position, bool>? visible,
        bool isDragon,
        bool showTongue)
    {
        if (segments.Count == 0)
        {
            return;
        }

        var count = segments.Count;

        // 1. mehke sence pod vsemi deli
        for (var i = count - 1; i >= 0; i--)
        {
            if (visible is not null && !visible(segments[i]))
            {
                continue;
            }

            var (cx, cy) = Center(board, segments[i], cell);
            ctx.DrawEllipse(
                Ui.Brush("#33000000"),
                null,
                new Point(cx, cy + cell * 0.10),
                cell * 0.44,
                cell * 0.34);
        }

        // 2. od repa proti glavi
        for (var i = count - 1; i >= 1; i--)
        {
            var position = segments[i];
            if (visible is not null && !visible(position))
            {
                continue;
            }

            var (cx, cy) = Center(board, position, cell);
            string part;
            double angle;
            if (i == count - 1)
            {
                part = "tail";
                if (count >= 2)
                {
                    var (dx, dy) = StepVec(segments[i - 1], segments[i], width, height, wrap);
                    angle = Math.Atan2(dy, dx);
                }
                else
                {
                    var (fx, fy) = fallbackDirection.Vector();
                    angle = Math.Atan2(fy, fx);
                }
            }
            else
            {
                var prev = StepVec(position, segments[i - 1], width, height, wrap);
                var next = StepVec(position, segments[i + 1], width, height, wrap);
                if (prev.Dx == -next.Dx && prev.Dy == -next.Dy)
                {
                    part = "body";
                    angle = prev.Dy == 0 ? 0 : Math.PI / 2;
                }
                else
                {
                    part = "corner";
                    angle = CornerAngle(prev, next);
                }
            }

            DrawSprite(ctx, assets.Snake(spriteId, part), cx, cy, cell, angle);

            if (!isDragon && skin is not null)
            {
                DrawSegmentEffect(ctx, skin, i, count - 1, cx, cy, cell, time);
            }
        }

        // 3. glava
        var headPosition = segments[0];
        var (hx, hy) = Center(board, headPosition, cell);
        double headAngle;
        if (count >= 2)
        {
            var (dx, dy) = StepVec(segments[1], segments[0], width, height, wrap);
            headAngle = Math.Atan2(dy, dx);
        }
        else
        {
            var (dx, dy) = fallbackDirection.Vector();
            headAngle = Math.Atan2(dy, dx);
        }

        DrawSprite(ctx, assets.Snake(spriteId, "head"), hx, hy, cell, headAngle);

        if (!isDragon && skin is not null)
        {
            DrawHeadEffect(ctx, skin, hx, hy, cell, time);
        }

        if (showTongue && !isDragon)
        {
            DrawTongue(ctx, hx, hy, headAngle, cell, time);
        }
    }

    private static (double X, double Y) Center(Rect board, Position position, double cell)
    {
        return (
            board.X + (position.X + 0.5) * cell,
            board.Y + (position.Y + 0.5) * cell);
    }

    private static (int Dx, int Dy) StepVec(Position from, Position to, int width, int height, bool wrap)
    {
        var dx = to.X - from.X;
        var dy = to.Y - from.Y;
        if (wrap)
        {
            if (dx > 1)
            {
                dx -= width;
            }
            else if (dx < -1)
            {
                dx += width;
            }

            if (dy > 1)
            {
                dy -= height;
            }
            else if (dy < -1)
            {
                dy += height;
            }
        }

        return (Math.Sign(dx), Math.Sign(dy));
    }

    private static double CornerAngle((int Dx, int Dy) first, (int Dx, int Dy) second)
    {
        static bool Has((int Dx, int Dy) a, (int Dx, int Dy) b, int dx, int dy)
        {
            return (a.Dx == dx && a.Dy == dy) || (b.Dx == dx && b.Dy == dy);
        }

        if (Has(first, second, -1, 0) && Has(first, second, 0, 1))
        {
            return 0;
        }

        if (Has(first, second, 0, -1) && Has(first, second, -1, 0))
        {
            return Math.PI / 2;
        }

        if (Has(first, second, 1, 0) && Has(first, second, 0, -1))
        {
            return Math.PI;
        }

        if (Has(first, second, 0, 1) && Has(first, second, 1, 0))
        {
            return 3 * Math.PI / 2;
        }

        return 0;
    }

    private static void DrawSprite(DrawingContext ctx, Bitmap bitmap, double cx, double cy, double size, double angle)
    {
        var source = new Rect(0, 0, bitmap.PixelSize.Width, bitmap.PixelSize.Height);
        var destination = new Rect(-size / 2, -size / 2, size, size);
        using (ctx.PushTransform(Matrix.CreateRotation(angle) * Matrix.CreateTranslation(cx, cy)))
        {
            ctx.DrawImage(bitmap, source, destination);
        }
    }

    private static void DrawSegmentEffect(
        DrawingContext ctx,
        SkinDefinition skin,
        int index,
        int bodyCount,
        double cx,
        double cy,
        double cell,
        double time)
    {
        var palette = skin.Palette;
        switch (skin.Effect)
        {
            case SkinEffect.Sheen:
                if (index % 3 == 0)
                {
                    var pulse = 0.45 + 0.35 * Math.Sin(time * 4.0 + index * 0.6);
                    DrawSoftGlow(ctx, cx, cy, cell * 0.30, skin.Palette.Accent, 0.16 * Math.Max(0, pulse));
                }

                break;

            case SkinEffect.Glint:
                if (index % 4 == 0)
                {
                    var pulse = 0.65 + 0.35 * Math.Sin(time * 5.0 + index);
                    Ui.Sparkle(ctx, cx, cy, cell * 0.22 * pulse, palette.Accent, 0.95);
                }

                break;

            case SkinEffect.Pulse:
                var alpha = 0.10 + 0.08 * Math.Sin(time * 4.0 - index * 0.5);
                if (alpha > 0.02)
                {
                    DrawSoftGlow(ctx, cx, cy, cell * 0.42, palette.Accent, alpha);
                }

                break;

            case SkinEffect.Sparkle:
                var sparkleAlpha = 0.50 + 0.38 * Math.Sin(time * 4.2 + index * 1.3);
                var sx = cx + Math.Cos(time * 2.2 + index * 1.7) * cell * 0.36;
                var sy = cy + Math.Sin(time * 2.8 + index * 2.1) * cell * 0.36;
                Ui.Sparkle(ctx, sx, sy, cell * 0.11, palette.Accent, sparkleAlpha);
                if (index % 4 == 1)
                {
                    Ui.Sparkle(
                        ctx,
                        cx + Math.Sin(time * 1.9 + index) * cell * 0.30,
                        cy + Math.Cos(time * 2.5 + index * 0.7) * cell * 0.30,
                        cell * 0.075,
                        palette.Accent,
                        Math.Abs(Math.Sin(time * 3.0 + index)));
                }

                break;

            case SkinEffect.Crown:
                if (index % 4 == 0)
                {
                    var pulse = 0.65 + 0.35 * Math.Sin(time * 4.0 + index * 0.8);
                    Ui.Sparkle(ctx, cx, cy, cell * 0.18 * pulse, palette.Accent, 0.95);
                }

                break;

            case SkinEffect.Ermine:
                if (index % 3 == 0)
                {
                    var pulse = 0.55 + 0.35 * Math.Sin(time * 3.6 + index);
                    Ui.Sparkle(ctx, cx, cy, cell * 0.15 * pulse, "#FFFFFF", 0.85);
                }

                break;

            case SkinEffect.Aurora:
                var aurora = palette.AuroraColors;
                if (!aurora.IsDefaultOrEmpty)
                {
                    var shift = (int)(time * 5.0);
                    var colorIndex = ((index + shift) % aurora.Length + aurora.Length) % aurora.Length;
                    DrawSoftGlow(ctx, cx, cy, cell * 0.40, aurora[colorIndex], 0.26);
                    var nextIndex = (colorIndex + 2) % aurora.Length;
                    Ui.Sparkle(
                        ctx,
                        cx + Math.Cos(time * 3.0 + index * 1.1) * cell * 0.30,
                        cy + Math.Sin(time * 2.4 + index * 1.4) * cell * 0.30,
                        cell * 0.10,
                        aurora[nextIndex],
                        0.75 + 0.25 * Math.Sin(time * 5.0 + index));
                }

                break;

            default:
                break;
        }
    }

    private static void DrawHeadEffect(DrawingContext ctx, SkinDefinition skin, double cx, double cy, double cell, double time)
    {
        switch (skin.Effect)
        {
            case SkinEffect.Aurora:
                var aurora = skin.Palette.AuroraColors;
                if (!aurora.IsDefaultOrEmpty)
                {
                    var idx = (int)(time * 6.0) % aurora.Length;
                    DrawSoftGlow(ctx, cx, cy, cell * 0.44, aurora[idx], 0.22);
                }

                break;
            case SkinEffect.Glint:
            case SkinEffect.Crown:
                var pulse = 0.5 + 0.5 * Math.Sin(time * 5.0);
                Ui.Sparkle(ctx, cx + cell * 0.28, cy - cell * 0.34, cell * 0.13 * pulse, skin.Palette.Accent, 0.8);
                break;
            default:
                break;
        }
    }

    private static void DrawSoftGlow(DrawingContext ctx, double cx, double cy, double radius, string colorHex, double alpha)
    {
        if (alpha <= 0.01 || radius <= 0.5)
        {
            return;
        }

        var color = Ui.Color(colorHex);
        for (var ring = 3; ring >= 1; ring--)
        {
            var fraction = ring / 3.0;
            var brush = new SolidColorBrush(Avalonia.Media.Color.FromArgb(
                (byte)(Math.Clamp(alpha, 0, 1) * 255 * (1.2 - fraction * 0.6)),
                color.R,
                color.G,
                color.B));
            ctx.DrawEllipse(brush, null, new Point(cx, cy), radius * fraction, radius * fraction * 0.86);
        }
    }

    private static void DrawTongue(DrawingContext ctx, double hx, double hy, double angle, double cell, double time)
    {
        var dx = Math.Cos(angle);
        var dy = Math.Sin(angle);
        var px = -dy;
        var py = dx;
        var flicker = 0.35 + 0.65 * Math.Max(0.0, Math.Sin(time * 6.5 + 0.4));
        var start = cell * 0.40;
        var length = cell * (0.08 + 0.16 * flicker);
        var x0 = hx + dx * start;
        var y0 = hy + dy * start;
        var x1 = x0 + dx * length;
        var y1 = y0 + dy * length;
        var x2 = x1 + dx * length * 0.55;
        var y2 = y1 + dy * length * 0.55;
        var pen = new Pen(Ui.Brush("#FF3B5C"), Math.Max(1.4, cell * 0.045), lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        ctx.DrawLine(pen, new Point(x0, y0), new Point(x1, y1));
        ctx.DrawLine(pen, new Point(x1, y1), new Point(x2 + px * length * 0.42, y2 + py * length * 0.42));
        ctx.DrawLine(pen, new Point(x1, y1), new Point(x2 - px * length * 0.42, y2 - py * length * 0.42));
    }
}
