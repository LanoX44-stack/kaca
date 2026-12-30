using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Kaca.Cli.Rendering;
using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Mechanics;
using Kaca.Core.Skins;

namespace Kaca.Gui;

/// <summary>Izris igralnega zaslona: plošča s tlemi in predmeti, kača, zmaj, megla, HUD in prekrivni zasloni.</summary>
public sealed class GameSceneRenderer
{
    private const double Margin = 28;
    private const double SidebarWidth = 264;
    private const double SidebarX = Ui.DesignWidth - Margin - SidebarWidth;
    private const double BoardGap = 24;

    private static readonly string[] ThemeDisplayNames =
    [
        "Travnik", "Sadovnjak", "Kamniti most", "Vrtinci", "Nočni gozd",
        "Led", "Rudnik", "Labirint", "Prestol",
    ];

    private static readonly string[] PortalColors = ["#38BDF8", "#F472B6", "#A78BFA"];

    private readonly GuiAssets _assets = GuiAssets.Instance;

    private int _lastScore;
    private double _scorePopTime = -10;
    private int _lastLevel;

    public void Render(DrawingContext ctx, GameSession session, double time)
    {
        ArgumentNullException.ThrowIfNull(ctx);
        ArgumentNullException.ThrowIfNull(session);

        var snapshot = session.Snapshot;
        var skin = session.Skin;
        var definition = snapshot.Definition;

        if (snapshot.LevelNumber != _lastLevel || snapshot.Score < _lastScore)
        {
            _lastLevel = snapshot.LevelNumber;
            _lastScore = snapshot.Score;
            _scorePopTime = -10;
        }
        else if (snapshot.Score != _lastScore)
        {
            _lastScore = snapshot.Score;
            _scorePopTime = time;
        }

        DrawBackdrop(ctx, definition.Number, time);

        var board = LayoutBoard(definition);
        DrawBoard(ctx, snapshot, skin, board, time);
        DrawSidebar(ctx, session, time);

        if (session.Paused)
        {
            DrawPauseOverlay(ctx, session);
        }
        else if (snapshot.Phase == GamePhase.GameOver)
        {
            DrawGameOverOverlay(ctx, session);
        }
    }

    private static Rect LayoutBoard(LevelDefinition definition)
    {
        var area = new Rect(
            Margin,
            Margin,
            Ui.DesignWidth - Margin * 2 - SidebarWidth - BoardGap,
            Ui.DesignHeight - Margin * 2);
        var cell = Math.Floor(Math.Min(area.Width / definition.Width, area.Height / definition.Height));
        cell = Math.Max(cell, 8);
        var width = cell * definition.Width;
        var height = cell * definition.Height;
        return new Rect(
            area.X + (area.Width - width) / 2,
            area.Y + (area.Height - height) / 2,
            width,
            height);
    }

    private static void DrawBackdrop(DrawingContext ctx, int levelNumber, double time)
    {
        var bounds = new Rect(0, 0, Ui.DesignWidth, Ui.DesignHeight);
        ctx.FillRectangle(Ui.LinearV("#070B16", "#0E1A31"), bounds);

        // mehki barvni odsevi glede na temo stopnje
        var (c1, c2) = levelNumber switch
        {
            1 or 2 => ("#34D399", "#F59E0B"),
            3 => ("#94A3B8", "#38BDF8"),
            4 => ("#818CF8", "#F472B6"),
            5 => ("#22C55E", "#1E3A8A"),
            6 => ("#7DD3FC", "#E0F2FE"),
            7 => ("#F97316", "#DC2626"),
            8 => ("#A855F7", "#F5B700"),
            _ => ("#F5B700", "#7C3AED"),
        };
        var drift = Math.Sin(time * 0.35) * 30;
        var b1 = Ui.Color(c1);
        ctx.DrawEllipse(
            new SolidColorBrush(Color.FromArgb(26, b1.R, b1.G, b1.B)),
            null,
            new Point(260 + drift, 120),
            520,
            360);
        var b2 = Ui.Color(c2);
        ctx.DrawEllipse(
            new SolidColorBrush(Color.FromArgb(22, b2.R, b2.G, b2.B)),
            null,
            new Point(1180 - drift, 820),
            560,
            380);
    }

    private void DrawBoard(DrawingContext ctx, GameSnapshot snapshot, SkinDefinition skin, Rect board, double time)
    {
        var definition = snapshot.Definition;
        var layout = snapshot.Layout;
        var cell = board.Width / definition.Width;

        // senca in okvir plošče
        Ui.RoundRect(ctx, board.Inflate(16), 26, Ui.Brush("#66000000"));
        Ui.RoundRect(
            ctx,
            board.Inflate(10),
            20,
            Ui.LinearV("#1D2B46", "#0A1120"),
            Ui.Brush("#3B4C6B"),
            2);
        Ui.RoundRect(ctx, board.Inflate(5), 14, null, Ui.Brush("#FFD44733"), 1.2);

        using (ctx.PushClip(board.Inflate(1)))
        {
            // 1. tla
            for (var y = 0; y < definition.Height; y++)
            {
                for (var x = 0; x < definition.Width; x++)
                {
                    var variant = VariantFor(x, y);
                    var rect = new Rect(
                        board.X + x * cell - 0.35,
                        board.Y + y * cell - 0.35,
                        cell + 0.7,
                        cell + 0.7);
                    ctx.DrawImage(_assets.Floor(definition.Number, variant), rect);
                }
            }

            // rahel zatemnitveni sloj poenoti teksturo tal in poudari predmete
            ctx.FillRectangle(Ui.Brush("#3D070C18"), board);

            // 2. predmeti in zmaj (megla skrije nevidna polja)
            var fogEnabled = definition.Mechanics.Fog;
            var head = snapshot.Head;
            var portalIndices = BuildPortalMap(layout);
            var ventPhase = FireVents.Phase(snapshot.Tick);
            var dragonSegments = snapshot.Dragon.IsPresent ? snapshot.Dragon.Segments : [];

            for (var y = 0; y < definition.Height; y++)
            {
                for (var x = 0; x < definition.Width; x++)
                {
                    var position = new Position(x, y);
                    var visibility = FogOfWar.Classify(position, head, snapshot.SeenStatic, fogEnabled);
                    if (visibility == CellVisibility.Hidden)
                    {
                        continue;
                    }

                    var rect = new Rect(board.X + x * cell, board.Y + y * cell, cell, cell);
                    var remembered = visibility == CellVisibility.Remembered;

                    if (layout.Rocks.Contains(position))
                    {
                        var rockIndex = Math.Abs(x * 3 + y * 5) % 3;
                        DrawSprite(ctx, _assets.Get($"rock:{rockIndex}"), rect, 0.94);
                        if (remembered)
                        {
                            continue;
                        }
                    }
                    else if (remembered)
                    {
                        continue;
                    }

                    if (layout.IceTiles.Contains(position))
                    {
                        DrawSprite(ctx, _assets.Get("ice"), rect, 0.96);
                    }

                    if (portalIndices.TryGetValue(position, out var portalIndex))
                    {
                        var color = PortalColors[Math.Min(portalIndex, PortalColors.Length - 1)];
                        var pulse = 0.5 + 0.5 * Math.Sin(time * 3.2 + portalIndex * 1.3);
                        DrawGlow(ctx, rect.Center.X, rect.Center.Y, cell * 0.52, color, 0.18 + 0.16 * pulse);
                        var key = portalIndex switch
                        {
                            0 => "portal:a",
                            1 => "portal:b",
                            _ => "portal:c",
                        };
                        DrawSprite(ctx, _assets.Get(key), rect, 0.90 + 0.05 * pulse, time * 0.6 + portalIndex);
                    }

                    if (layout.Vents.Contains(position))
                    {
                        var ventKey = ventPhase switch
                        {
                            FireVentPhase.Warning => "vent:warning",
                            FireVentPhase.Eruption => "vent:eruption",
                            _ => "vent:calm",
                        };
                        if (ventPhase == FireVentPhase.Warning)
                        {
                            var pulse = 0.5 + 0.5 * Math.Sin(time * 9.0);
                            DrawGlow(ctx, rect.Center.X, rect.Center.Y, cell * 0.55, "#F59E0B", 0.20 + 0.22 * pulse);
                            DrawSprite(ctx, _assets.Get(ventKey), rect, 0.88 + 0.08 * pulse);
                        }
                        else if (ventPhase == FireVentPhase.Eruption)
                        {
                            var pulse = 0.5 + 0.5 * Math.Sin(time * 14.0);
                            DrawGlow(ctx, rect.Center.X, rect.Center.Y, cell * 0.72, "#EF4444", 0.42 + 0.25 * pulse);
                            DrawSprite(ctx, _assets.Get(ventKey), rect, 1.02 + 0.10 * pulse);
                        }
                        else
                        {
                            DrawSprite(ctx, _assets.Get(ventKey), rect, 0.88);
                        }
                    }
                }
            }

            // zmaj pred meglo (skrit, če je v megli)
            if (snapshot.Dragon.IsPresent)
            {
                SnakePainter.DrawBoardDragon(
                    ctx,
                    _assets,
                    snapshot,
                    board,
                    cell,
                    p => FogOfWar.Classify(p, head, snapshot.SeenStatic, fogEnabled) != CellVisibility.Hidden);
            }

            // jabolko (nad zmajem, pod meglo)
            if (snapshot.Apple is { } apple)
            {
                var visibility = FogOfWar.Classify(apple, head, snapshot.SeenStatic, fogEnabled);
                if (visibility != CellVisibility.Hidden)
                {
                    var rect = new Rect(board.X + apple.X * cell, board.Y + apple.Y * cell, cell, cell);
                    var pulse = 0.5 + 0.5 * Math.Sin(time * 4.2);
                    DrawGlow(ctx, rect.Center.X, rect.Center.Y, cell * 0.62, "#F87171", 0.22 + 0.18 * pulse);
                    DrawSprite(ctx, _assets.Get("apple"), rect, 0.84 + 0.06 * pulse, Math.Sin(time * 2.1) * 0.06);
                    var sparkleAngle = time * 1.8;
                    Ui.Sparkle(
                        ctx,
                        rect.Center.X + Math.Cos(sparkleAngle) * cell * 0.42,
                        rect.Center.Y + Math.Sin(sparkleAngle) * cell * 0.42,
                        cell * 0.10,
                        "#FFF3B0",
                        0.55 + 0.35 * pulse);
                }
            }

            // stražarji
            foreach (var guard in snapshot.Guards)
            {
                var visibility = FogOfWar.Classify(guard.Position, head, snapshot.SeenStatic, fogEnabled);
                if (visibility == CellVisibility.Hidden)
                {
                    continue;
                }

                var rect = new Rect(
                    board.X + guard.Position.X * cell,
                    board.Y + guard.Position.Y * cell,
                    cell,
                    cell);
                var pulse = 0.5 + 0.5 * Math.Sin(time * 5.0 + guard.Index);
                DrawGlow(ctx, rect.Center.X, rect.Center.Y, cell * 0.46, "#F59E0B", 0.16 + 0.12 * pulse);
                ctx.DrawEllipse(
                    Ui.Brush("#40000000"),
                    null,
                    new Point(rect.Center.X, rect.Center.Y + cell * 0.36),
                    cell * 0.32,
                    cell * 0.13);
                DrawSprite(ctx, _assets.Get("guard"), rect, 0.92, Math.Sin(time * 4.0 + guard.Index) * 0.03);
            }

            // megla: zatemni skrita in le delno vidna polja
            if (fogEnabled)
            {
                var hiddenBrush = Ui.Brush("#F20A1020");
                var rememberedBrush = Ui.Brush("#A60A1020");
                for (var y = 0; y < definition.Height; y++)
                {
                    for (var x = 0; x < definition.Width; x++)
                    {
                        var position = new Position(x, y);
                        var visibility = FogOfWar.Classify(position, head, snapshot.SeenStatic, true);
                        if (visibility == CellVisibility.Lit)
                        {
                            continue;
                        }

                        var rect = new Rect(board.X + x * cell, board.Y + y * cell, cell + 0.5, cell + 0.5);
                        ctx.FillRectangle(visibility == CellVisibility.Hidden ? hiddenBrush : rememberedBrush, rect);
                    }
                }
            }

            // 3. kača (vedno vidna, tudi v megli)
            SnakePainter.DrawBoardSnake(ctx, _assets, snapshot, skin, board, cell, time);
        }

        // tanek zlati rob plošče in okrasni vogali
        var cornerBrush = Ui.Brush("#FFD447");
        var cornerLength = Math.Min(26, board.Width * 0.08);
        foreach (var (cx, cy, sx, sy) in new[]
                 {
                     (board.X - 10, board.Y - 10, 1, 1),
                     (board.Right + 10, board.Y - 10, -1, 1),
                     (board.X - 10, board.Bottom + 10, 1, -1),
                     (board.Right + 10, board.Bottom + 10, -1, -1),
                 })
        {
            ctx.DrawLine(new Pen(cornerBrush, 2.5, lineCap: PenLineCap.Round), new Point(cx, cy), new Point(cx + cornerLength * sx, cy));
            ctx.DrawLine(new Pen(cornerBrush, 2.5, lineCap: PenLineCap.Round), new Point(cx, cy), new Point(cx, cy + cornerLength * sy));
        }
    }

    private static int VariantFor(int x, int y)
    {
        var h = (x * 73856093) ^ (y * 19349663);
        return (h >> 4) & 3;
    }

    private static Dictionary<Position, int> BuildPortalMap(LevelLayout layout)
    {
        var map = new Dictionary<Position, int>();
        for (var i = 0; i < layout.Portals.Length; i++)
        {
            var pair = layout.Portals[i];
            map[pair.A] = i;
            map[pair.B] = i;
        }

        return map;
    }

    private void DrawSidebar(DrawingContext ctx, GameSession session, double time)
    {
        var snapshot = session.Snapshot;
        var skin = session.Skin;
        var definition = snapshot.Definition;
        var hud = HudModel.FromSnapshot(snapshot, skin, session.BestScore, session.Paused);

        var x = SidebarX;
        var y = Margin;
        var w = SidebarWidth;
        var h = Ui.DesignHeight - Margin * 2;
        var left = x + 22;
        var contentWidth = w - 44;

        Ui.RoundRect(ctx, new Rect(x, y + 4, w, h), 22, Ui.Brush("#55000000"));
        Ui.RoundRect(ctx, new Rect(x, y, w, h), 22, Ui.LinearV("#18243CF5", "#0A1222F7"), Ui.Brush("#3B4C6B"), 1.5);
        // zlati poudarek na vrhu
        Ui.RoundRect(ctx, new Rect(x + 22, y, w - 44, 3), 2, Ui.LinearH("#F5B70000", "#FFD447"));

        var cursor = y + 26;
        Ui.Text(ctx, $"STOPNJA {snapshot.LevelNumber} / {LevelCatalog.Count}", left, cursor, 12.5, Ui.Gold, Ui.Bold);
        cursor += 20;
        Ui.Text(ctx, definition.Name, left, cursor, 24, Ui.Ink, Ui.Bold, maxWidth: contentWidth);
        cursor += 34;
        Ui.Text(
            ctx,
            $"Tema: {ThemeDisplayNames[GuiAssets.ThemeIndexForLevel(definition.Number)]}",
            left,
            cursor,
            13,
            Ui.Muted,
            Ui.Medium);
        cursor += 28;
        Line(ctx, left, cursor, contentWidth);
        cursor += 16;

        // točke
        Ui.Text(ctx, "TOČKE", left, cursor, 12, Ui.Muted, Ui.Bold);
        cursor += 18;
        var pop = Math.Clamp(1.0 - (time - _scorePopTime) * 6.0, 0.0, 1.0);
        var scoreSize = 44 + 8 * pop;
        Ui.Text(
            ctx,
            Ui.FormatNumber(snapshot.Score),
            left,
            cursor - pop * 4,
            scoreSize,
            Ui.Gold,
            Ui.ExtraBold,
            brush: Ui.LinearV("#FFF3B0", "#F5B700"),
            shadow: "#00000099");
        cursor += 62;
        var bestText = session.BestScore is { } best ? Ui.FormatNumber(best) : "—";
        Ui.Text(ctx, "NAJBOLJE", left, cursor, 11.5, Ui.Muted, Ui.Bold);
        Ui.Text(ctx, bestText, left + contentWidth, cursor - 2, 14, Ui.InkSoft, Ui.SemiBold, TextAlign.Right);
        cursor += 28;

        // jabolka
        Ui.Text(ctx, "JABOLKA", left, cursor, 11.5, Ui.Muted, Ui.Bold);
        Ui.Text(
            ctx,
            $"{snapshot.ApplesEaten} / {snapshot.ApplesToWin}",
            left + contentWidth,
            cursor - 2,
            14,
            Ui.InkSoft,
            Ui.SemiBold,
            TextAlign.Right);
        cursor += 22;
        var total = Math.Max(1, snapshot.ApplesToWin);
        const int perRow = 12;
        var dotRadius = 4.6;
        var step = Math.Min(17.0, (contentWidth - 8) / perRow);
        for (var i = 0; i < total; i++)
        {
            var col = i % perRow;
            var row = i / perRow;
            var px = left + 6 + col * step;
            var py = cursor + 5 + row * 16;
            var eaten = i < snapshot.ApplesEaten;
            var fill = eaten ? Ui.Brush("#FB7185") : Ui.Brush("#243147");
            var stroke = eaten ? Ui.Brush("#FECDD3") : Ui.Brush("#3B4C6B");
            Ui.Circle(ctx, px, py, dotRadius, fill, stroke, 1);
        }

        var dotRows = (total + perRow - 1) / perRow;
        cursor += dotRows * 16 + 14;
        Line(ctx, left, cursor, contentWidth);
        cursor += 16;

        // skin
        var bodyColor = Ui.Color(skin.Palette.Body);
        Ui.RoundRect(
            ctx,
            new Rect(left, cursor, 46, 46),
            14,
            new SolidColorBrush(Color.FromArgb(150, bodyColor.R, bodyColor.G, bodyColor.B)),
            Ui.Brush(skin.Palette.Accent),
            1.5);
        SnakePainter.DrawHeadIcon(ctx, _assets, skin, left + 23, cursor + 23, 44);
        Ui.Text(ctx, "SKIN", left + 58, cursor + 1, 10.5, Ui.Muted, Ui.Bold);
        Ui.Text(ctx, skin.Name, left + 58, cursor + 15, 18, Ui.Ink, Ui.Bold);
        Ui.Text(ctx, EffectName(skin.Effect), left + 58, cursor + 39, 11.5, Ui.Muted, Ui.Regular);
        cursor += 62;
        Line(ctx, left, cursor, contentWidth);
        cursor += 16;

        // posebnosti stopnje
        Ui.Text(ctx, "POSEBNOSTI", left, cursor, 11.5, Ui.Muted, Ui.Bold);
        cursor += 22;
        var bottomLimit = y + h - 126;
        var mechanics = definition.Mechanics;
        AddMechanicRow(
            ctx,
            "rob",
            definition.Edge == EdgeBehavior.Solid ? "Robovi: trdni" : "Robovi: prehodni",
            null,
            ref cursor,
            left,
            bottomLimit);
        if (mechanics.RockCount > 0)
        {
            AddMechanicRow(ctx, "rock:0", $"Skale: {mechanics.RockCount}", null, ref cursor, left, bottomLimit);
        }

        if (mechanics.PortalPairs > 0)
        {
            AddMechanicRow(ctx, "portal:a", $"Portali: {mechanics.PortalPairs * 2} ({mechanics.PortalPairs} para)", null, ref cursor, left, bottomLimit);
        }

        if (mechanics.HasIce)
        {
            AddMechanicRow(ctx, "ice", "Ledena tla: 2 koraka", null, ref cursor, left, bottomLimit);
        }

        if (mechanics.HasFireVents)
        {
            var ventColor = FireVents.IsLethal(snapshot.Tick) ? Ui.Red : Ui.InkSoft;
            AddMechanicRow(ctx, "vent:calm", "Ognjene odprtine", hud.VentStatus, ref cursor, left, bottomLimit, ventColor);
        }

        if (mechanics.HasGuards)
        {
            AddMechanicRow(ctx, "guard", $"Stražarji: {mechanics.GuardLoopCount}", null, ref cursor, left, bottomLimit);
        }

        if (mechanics.Dragon)
        {
            var dragonColor = hud.DragonStatus == "ob kači" ? Ui.Pink : Ui.InkSoft;
            AddMechanicRow(ctx, "guard", "Zmaj", hud.DragonStatus, ref cursor, left, bottomLimit, dragonColor);
        }

        if (mechanics.Fog)
        {
            AddMechanicRow(ctx, "fog:0", "Megla: vidnost 4", null, ref cursor, left, bottomLimit);
        }

        // noge: bližnjice
        var hintsTop = y + h - 112;
        Line(ctx, left, hintsTop, contentWidth);
        var hintRows = new (string Key, string Label)[]
        {
            ("P", "pavza / nadaljuj"),
            ("R", "ponovni zagon"),
            ("Esc", "glavni meni"),
            ("F11", "celoten zaslon"),
        };
        for (var i = 0; i < hintRows.Length; i++)
        {
            var rowY = hintsTop + 12 + i * 24;
            var keyWidth = hintRows[i].Key.Length > 1 ? 40 : 26;
            Ui.KeyCap(ctx, new Rect(left, rowY, keyWidth, 20), hintRows[i].Key);
            Ui.Text(ctx, hintRows[i].Label, left + keyWidth + 10, rowY + 2, 12.5, Ui.Muted, Ui.Regular);
        }

        // opozorilo nad nogami (npr. shranjevanje ni uspelo)
        if (!string.IsNullOrWhiteSpace(hud.Notice))
        {
            Ui.Text(ctx, hud.Notice, left, hintsTop - 22, 11, Ui.Amber, Ui.Medium, maxWidth: contentWidth);
        }
    }

    private void AddMechanicRow(
        DrawingContext ctx,
        string iconKey,
        string label,
        string? value,
        ref double cursor,
        double left,
        double bottomLimit,
        string? valueColor = null)
    {
        if (cursor + 26 > bottomLimit)
        {
            return;
        }

        var rowRect = new Rect(left, cursor, 24, 24);
        if (iconKey == "rob")
        {
            var solid = label.Contains("trdni", StringComparison.Ordinal);
            var pen = new Pen(Ui.Brush(solid ? "#F59E0B" : "#38BDF8"), 2.5, lineJoin: PenLineJoin.Round);
            ctx.DrawRectangle(
                solid ? Ui.Brush("#F59E0B33") : null,
                pen,
                new Rect(left + 5, cursor + 5, 14, 14),
                3,
                3);
            if (!solid)
            {
                Ui.Line(ctx, left + 10, cursor + 9, left + 13, cursor + 12, "#38BDF8", 1.5);
                Ui.Line(ctx, left + 13, cursor + 12, left + 10, cursor + 15, "#38BDF8", 1.5);
            }
        }
        else
        {
            DrawSprite(ctx, _assets.Get(iconKey), rowRect, 0.96);
        }

        var text = value is null ? label : $"{label}: {value}";
        var size = text.Length > 28 ? 11.5 : 13;
        Ui.Text(ctx, text, left + 32, cursor + 3, size, valueColor ?? Ui.InkSoft, Ui.Medium, maxWidth: 204);
        cursor += 28;
    }

    private static void Line(DrawingContext ctx, double x, double y, double width)
    {
        Ui.Line(ctx, x, y, x + width, y, "#FFFFFF14", 1);
    }

    private void DrawPauseOverlay(DrawingContext ctx, GameSession session)
    {
        var snapshot = session.Snapshot;
        ctx.FillRectangle(Ui.Brush("#B8050A16"), new Rect(0, 0, Ui.DesignWidth, Ui.DesignHeight));
        var card = new Rect(500, 290, 600, 320);
        Ui.RoundRect(ctx, new Rect(card.X, card.Y + 8, card.Width, card.Height), 28, Ui.Brush("#66000000"));
        Ui.RoundRect(ctx, card, 28, Ui.LinearV("#1B2942FA", "#0B1322FC"), Ui.Brush(Ui.Gold), 2);
        Ui.Sparkle(ctx, 540, 330, 14, Ui.Gold, 0.9);
        Ui.Sparkle(ctx, 1060, 570, 12, Ui.Gold, 0.7);
        Ui.Text(ctx, "PAVZA", 800, 322, 56, Ui.Gold, Ui.ExtraBold, TextAlign.Center, brush: Ui.LinearV("#FFF3B0", "#F5B700"));
        Ui.Text(
            ctx,
            $"Stopnja {snapshot.LevelNumber} · {snapshot.LevelName} · {Ui.FormatNumber(snapshot.Score)} točk",
            800,
            402,
            16,
            Ui.InkSoft,
            Ui.Medium,
            TextAlign.Center);

        var rows = new (string Key, string Label)[]
        {
            ("P", "nadaljuj igro"),
            ("R", "začni stopnjo znova"),
            ("Esc", "vrni se v glavni meni"),
        };
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 452 + i * 44;
            var keyWidth = rows[i].Key.Length > 1 ? 56 : 40;
            var totalWidth = keyWidth + 12 + 190;
            var x = 800 - totalWidth / 2.0;
            Ui.KeyCap(ctx, new Rect(x, y, keyWidth, 30), rows[i].Key);
            Ui.Text(ctx, rows[i].Label, x + keyWidth + 12, y + 4, 16, Ui.Ink, Ui.Medium);
        }
    }

    private void DrawGameOverOverlay(DrawingContext ctx, GameSession session)
    {
        var snapshot = session.Snapshot;
        ctx.FillRectangle(Ui.Brush("#CC050914"), new Rect(0, 0, Ui.DesignWidth, Ui.DesignHeight));
        var card = new Rect(460, 256, 680, 388);
        Ui.RoundRect(ctx, new Rect(card.X, card.Y + 8, card.Width, card.Height), 28, Ui.Brush("#66000000"));
        Ui.RoundRect(ctx, card, 28, Ui.LinearV("#251A2AFA", "#0B1322FC"), Ui.Brush(Ui.Red), 2);
        Ui.Text(ctx, "KONEC IGRE", 800, 288, 50, Ui.Red, Ui.ExtraBold, TextAlign.Center);
        Ui.Text(
            ctx,
            HudModel.DescribeDeathCause(snapshot.DeathCause),
            800,
            362,
            21,
            Ui.Ink,
            Ui.SemiBold,
            TextAlign.Center);
        Ui.Text(
            ctx,
            $"Stopnja {snapshot.LevelNumber} · {snapshot.LevelName}",
            800,
            398,
            14,
            Ui.Muted,
            Ui.Regular,
            TextAlign.Center);

        Ui.RoundRect(ctx, new Rect(540, 436, 520, 68), 16, Ui.Brush("#0B1322CC"), Ui.Brush("#334155"), 1);
        Ui.Text(ctx, "TOČKE", 580, 452, 11.5, Ui.Muted, Ui.Bold);
        Ui.Text(ctx, Ui.FormatNumber(snapshot.Score), 580, 466, 26, Ui.Gold, Ui.ExtraBold);
        Ui.Text(ctx, "JABOLKA", 792, 452, 11.5, Ui.Muted, Ui.Bold);
        Ui.Text(ctx, $"{snapshot.ApplesEaten} / {snapshot.ApplesToWin}", 792, 468, 22, Ui.Ink, Ui.Bold);
        if (session.BestScore is { } best)
        {
            Ui.Text(ctx, "NAJBOLJE", 968, 452, 11.5, Ui.Muted, Ui.Bold);
            Ui.Text(ctx, Ui.FormatNumber(best), 968, 469, 20, Ui.InkSoft, Ui.SemiBold);
        }

        var rows = new (string Key, string Label)[]
        {
            ("R", "poskusi znova (isti seed)"),
            ("Esc", "vrni se v glavni meni"),
        };
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 532 + i * 44;
            var keyWidth = rows[i].Key.Length > 1 ? 56 : 40;
            var totalWidth = keyWidth + 12 + 250;
            var x = 800 - totalWidth / 2.0;
            Ui.KeyCap(ctx, new Rect(x, y, keyWidth, 30), rows[i].Key);
            Ui.Text(ctx, rows[i].Label, x + keyWidth + 12, y + 4, 16, Ui.Ink, Ui.Medium);
        }
    }

    private static string EffectName(SkinEffect effect)
    {
        return effect switch
        {
            SkinEffect.Sheen => "mehek lesk",
            SkinEffect.Glint => "bleščeče iskrice",
            SkinEffect.Pulse => "utripajoča avra",
            SkinEffect.Sparkle => "zvezdni prah",
            SkinEffect.Crown => "kraljevska krona",
            SkinEffect.Ermine => "hermelin sijaj",
            SkinEffect.Aurora => "polarna avrora",
            _ => "klasičen videz",
        };
    }

    private static void DrawSprite(DrawingContext ctx, Bitmap bitmap, Rect cell, double scale, double angle = 0)
    {
        var size = Math.Min(cell.Width, cell.Height) * scale;
        var source = new Rect(0, 0, bitmap.PixelSize.Width, bitmap.PixelSize.Height);
        var destination = new Rect(-size / 2, -size / 2, size, size);
        using (ctx.PushTransform(
                   Matrix.CreateRotation(angle) * Matrix.CreateTranslation(cell.Center.X, cell.Center.Y)))
        {
            ctx.DrawImage(bitmap, source, destination);
        }
    }

    private static void DrawGlow(DrawingContext ctx, double cx, double cy, double radius, string colorHex, double alpha)
    {
        if (alpha <= 0.01 || radius <= 0.5)
        {
            return;
        }

        var color = Ui.Color(colorHex);
        var clamped = Math.Clamp(alpha, 0, 1);
        for (var ring = 3; ring >= 1; ring--)
        {
            var fraction = ring / 3.0;
            var ringAlpha = clamped * (0.45 - fraction * 0.11);
            var brush = new SolidColorBrush(Color.FromArgb((byte)(Math.Clamp(ringAlpha, 0, 1) * 255), color.R, color.G, color.B));
            ctx.DrawEllipse(brush, null, new Point(cx, cy), radius * fraction, radius * fraction);
        }
    }
}
