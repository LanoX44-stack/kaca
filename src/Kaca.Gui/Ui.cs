using System.Globalization;
using Avalonia;
using Avalonia.Media;

namespace Kaca.Gui;

public enum TextAlign
{
    Left = 0,
    Center = 1,
    Right = 2,
}

/// <summary>Skupne risarske in barvne pomožne funkcije grafičnega vmesnika.</summary>
public static class Ui
{
    public const double DesignWidth = 1600;
    public const double DesignHeight = 900;

    public const string Ink = "#F8FAFC";
    public const string InkSoft = "#CBD5E1";
    public const string Muted = "#94A3B8";
    public const string MutedDark = "#64748B";
    public const string Gold = "#FFD447";
    public const string GoldDeep = "#F5B700";
    public const string GoldLight = "#FFF3B0";
    public const string Emerald = "#34D399";
    public const string Green = "#4ADE80";
    public const string Cyan = "#38BDF8";
    public const string Pink = "#F472B6";
    public const string Red = "#FB7185";
    public const string Amber = "#F59E0B";
    public const string PanelDark = "#0E172A";
    public const string DarkInk = "#1B1504";

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("sl-SI");
    private static readonly Dictionary<string, IBrush> BrushCache = new(StringComparer.Ordinal);

    public static readonly FontFamily FontFamily = GuiAssets.Instance.FontFamily;
    public static readonly Typeface Regular = new(FontFamily, FontStyle.Normal, FontWeight.Normal);
    public static readonly Typeface Medium = new(FontFamily, FontStyle.Normal, FontWeight.Medium);
    public static readonly Typeface SemiBold = new(FontFamily, FontStyle.Normal, FontWeight.SemiBold);
    public static readonly Typeface Bold = new(FontFamily, FontStyle.Normal, FontWeight.Bold);
    public static readonly Typeface ExtraBold = new(FontFamily, FontStyle.Normal, FontWeight.ExtraBold);

    public static Color Color(string hex) => Avalonia.Media.Color.Parse(hex);

    public static IBrush Brush(string hex)
    {
        if (!BrushCache.TryGetValue(hex, out var brush))
        {
            brush = new SolidColorBrush(Color(hex));
            BrushCache[hex] = brush;
        }

        return brush;
    }

    public static IBrush LinearV(string top, string bottom)
    {
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color(top), 0),
                new GradientStop(Color(bottom), 1),
            },
        };
    }

    public static IBrush LinearH(string left, string right)
    {
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color(left), 0),
                new GradientStop(Color(right), 1),
            },
        };
    }

    public static IBrush LinearDiag(string from, string to)
    {
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color(from), 0),
                new GradientStop(Color(to), 1),
            },
        };
    }

    public static FormattedText Format(
        string text,
        double size,
        IBrush brush,
        Typeface? typeface = null,
        double maxWidth = double.PositiveInfinity)
    {
        var formatted = new FormattedText(
            text,
            Culture,
            FlowDirection.LeftToRight,
            typeface ?? Regular,
            size,
            brush);
        if (!double.IsPositiveInfinity(maxWidth))
        {
            formatted.MaxTextWidth = maxWidth;
        }

        return formatted;
    }

    /// <summary>Nariše besedilo in vrne izmerjeni FormattedText (za nadaljnje pozicioniranje).</summary>
    public static FormattedText Text(
        DrawingContext ctx,
        string text,
        double x,
        double y,
        double size,
        string color,
        Typeface? typeface = null,
        TextAlign align = TextAlign.Left,
        double maxWidth = double.PositiveInfinity,
        IBrush? brush = null,
        string? shadow = null)
    {
        var paint = brush ?? Brush(color);
        var formatted = Format(text, size, paint, typeface, maxWidth);
        if (align == TextAlign.Center)
        {
            formatted.TextAlignment = Avalonia.Media.TextAlignment.Center;
        }

        var layoutWidth = double.IsPositiveInfinity(maxWidth) ? formatted.Width : maxWidth;
        var dx = align switch
        {
            TextAlign.Center => x - layoutWidth / 2,
            TextAlign.Right => x - layoutWidth,
            _ => x,
        };

        if (shadow is not null)
        {
            var shadowFormatted = Format(text, size, Brush(shadow), typeface, maxWidth);
            if (align == TextAlign.Center)
            {
                shadowFormatted.TextAlignment = Avalonia.Media.TextAlignment.Center;
            }

            ctx.DrawText(shadowFormatted, new Point(dx, y + 4));
        }

        ctx.DrawText(formatted, new Point(dx, y));
        return formatted;
    }

    public static void RoundRect(
        DrawingContext ctx,
        Rect rect,
        double radius,
        IBrush? fill,
        IBrush? stroke = null,
        double strokeWidth = 1)
    {
        ctx.DrawRectangle(fill, stroke is null ? null : new Pen(stroke, strokeWidth), rect, radius, radius);
    }

    public static void Line(DrawingContext ctx, double x1, double y1, double x2, double y2, string color, double width = 1)
    {
        ctx.DrawLine(new Pen(Brush(color), width), new Point(x1, y1), new Point(x2, y2));
    }

    public static void Circle(DrawingContext ctx, double cx, double cy, double radius, IBrush? fill, IBrush? stroke = null, double strokeWidth = 1)
    {
        ctx.DrawEllipse(fill, stroke is null ? null : new Pen(stroke, strokeWidth), new Point(cx, cy), radius, radius);
    }

    public static void Polygon(DrawingContext ctx, IReadOnlyList<Point> points, IBrush? fill, IBrush? stroke = null, double strokeWidth = 1)
    {
        if (points.Count < 2)
        {
            return;
        }

        var geometry = new StreamGeometry();
        using (var stream = geometry.Open())
        {
            stream.BeginFigure(points[0], fill is not null);
            for (var i = 1; i < points.Count; i++)
            {
                stream.LineTo(points[i]);
            }

            stream.EndFigure(fill is not null);
        }

        ctx.DrawGeometry(fill, stroke is null ? null : new Pen(stroke, strokeWidth, lineJoin: PenLineJoin.Round), geometry);
    }

    public static void Sparkle(DrawingContext ctx, double cx, double cy, double radius, string color, double alpha = 1)
    {
        if (radius <= 0.2 || alpha <= 0.01)
        {
            return;
        }

        var inner = radius * 0.24;
        var points = new[]
        {
            new Point(cx, cy - radius),
            new Point(cx + inner, cy - inner),
            new Point(cx + radius, cy),
            new Point(cx + inner, cy + inner),
            new Point(cx, cy + radius),
            new Point(cx - inner, cy + inner),
            new Point(cx - radius, cy),
            new Point(cx - inner, cy - inner),
        };
        var baseColor = Color(color);
        var brush = new SolidColorBrush(Avalonia.Media.Color.FromArgb((byte)(Math.Clamp(alpha, 0, 1) * 255), baseColor.R, baseColor.G, baseColor.B));
        Polygon(ctx, points, brush);
    }

    public static void Check(DrawingContext ctx, double cx, double cy, double size, string color, double width = 3)
    {
        var pen = new Pen(Brush(color), width, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        ctx.DrawLine(pen, new Point(cx - size * 0.5, cy), new Point(cx - size * 0.1, cy + size * 0.4));
        ctx.DrawLine(pen, new Point(cx - size * 0.1, cy + size * 0.4), new Point(cx + size * 0.55, cy - size * 0.42));
    }

    public static void LockIcon(DrawingContext ctx, double x, double y, double w, double h, string color)
    {
        var pen = new Pen(Brush(color), Math.Max(2, w * 0.14), lineCap: PenLineCap.Round);
        var r = w * 0.36;
        ctx.DrawRectangle(Brush(color), null, new Rect(x, y + h * 0.42, w, h * 0.58), w * 0.16, w * 0.16);
        var arcGeometry = new StreamGeometry();
        using (var stream = arcGeometry.Open())
        {
            stream.BeginFigure(new Point(x + w * 0.18, y + h * 0.44), false);
            stream.LineTo(new Point(x + w * 0.18, y + h * 0.30));
            stream.ArcTo(
                new Point(x + w * 0.82, y + h * 0.30),
                new Size(r, r),
                0,
                false,
                SweepDirection.CounterClockwise);
            stream.LineTo(new Point(x + w * 0.82, y + h * 0.44));
            stream.EndFigure(false);
        }

        ctx.DrawGeometry(null, pen, arcGeometry);
    }

    public static void KeyCap(DrawingContext ctx, Rect rect, string label, bool active = true)
    {
        var fill = active ? Brush("#1E293B") : Brush("#131B2E");
        var stroke = active ? Brush("#475569") : Brush("#2A3448");
        RoundRect(ctx, new Rect(rect.X, rect.Y + 3, rect.Width, rect.Height), 9, Brush("#03071299"));
        RoundRect(ctx, rect, 9, fill, stroke, 1.5);
        Text(
            ctx,
            label,
            rect.X + rect.Width / 2,
            rect.Y + rect.Height / 2 - 10,
            15,
            active ? Ink : MutedDark,
            SemiBold,
            TextAlign.Center);
    }

    public static string FormatNumber(int value) => value.ToString("N0", Culture).Replace('\u00A0', ' ').Replace(",", ".");

    public static string FormatBool(bool value) => value ? "da" : "ne";
}
