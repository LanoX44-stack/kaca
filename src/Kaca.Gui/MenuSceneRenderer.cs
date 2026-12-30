using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Kaca.Cli.App;
using Kaca.Core.Levels;
using Kaca.Core.Progression;
using Kaca.Core.Skins;

namespace Kaca.Gui;

/// <summary>Izris vseh menijev in zaključnih zaslonov grafične različice.</summary>
public sealed class MenuSceneRenderer
{
    private const double DesignWidth = Ui.DesignWidth;
    private const double DesignHeight = Ui.DesignHeight;

    private static readonly string[] MainLabels =
    [
        "Igraj",
        "Stopnje",
        "Skini",
        "Kako igrati",
        "Ponastavi napredek",
        "Izhod",
    ];

    private static readonly string[] MainHints =
    [
        "Nadaljuj tam, kjer si končal",
        "Izberi med devetimi kraljestvi",
        "Poglej in izberi svojo kačo",
        "Tipke, pravila in posebnosti",
        "Izbriši napredek in začni znova",
        "Zapri igro",
    ];

    private static readonly string[] SparklePalette = ["#FFD447", "#FFF3B0", "#38BDF8", "#34D399", "#F472B6"];

    private readonly record struct SparkleDot(double X, double Y, double Size, double Speed, double Phase, int ColorIndex);

    private static readonly SparkleDot[] BackdropSparkles = CreateSparkles(30);

    private readonly GuiAssets _assets = GuiAssets.Instance;

    public void Render(
        DrawingContext ctx,
        GameController controller,
        double time,
        string? hoveredKey,
        Action<HitRegion> register)
    {
        ArgumentNullException.ThrowIfNull(ctx);
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(register);

        var menu = controller.Menu;
        switch (menu.Kind)
        {
            case MenuScreenKind.MainMenu:
                DrawMainMenu(ctx, menu, controller, time, hoveredKey, register);
                break;
            case MenuScreenKind.LevelSelect:
                DrawBackdrop(ctx, time, "#1B2E4A", "#0B1322", "#FFD447");
                DrawScreenHeader(ctx, "Stopnje", "Izberi kraljestvo — odklenjena so tista, ki si jih že osvojil.");
                DrawLevelSelect(ctx, menu, time, hoveredKey, register);
                break;
            case MenuScreenKind.SkinSelect:
                DrawBackdrop(ctx, time, "#1E2A46", "#0B1322", "#34D399");
                DrawScreenHeader(ctx, "Skini", "Kozmetični videzi kače — odklenejo se z dokončanjem stopenj.");
                DrawSkinSelect(ctx, menu, time, hoveredKey, register);
                break;
            case MenuScreenKind.HowToPlay:
                DrawBackdrop(ctx, time, "#1C2C48", "#0B1322", "#38BDF8");
                DrawScreenHeader(ctx, "Kako igrati", "Vse, kar moraš vedeti o tipkah, pravilih in posebnostih.");
                DrawHowToPlay(ctx, time, hoveredKey, register);
                break;
            case MenuScreenKind.ConfirmReset:
                DrawBackdrop(ctx, time, "#2A1C2C", "#0B1322", "#FB7185");
                DrawConfirmReset(ctx, hoveredKey, register);
                break;
            case MenuScreenKind.LevelComplete:
                DrawBackdrop(ctx, time, "#1D2A46", "#0B1322", "#FFD447");
                DrawLevelComplete(ctx, menu, time, hoveredKey, register);
                break;
            case MenuScreenKind.FinalEnding:
                DrawFinalEnding(ctx, time, hoveredKey, register);
                break;
            default:
                break;
        }
    }

    // ---------------------------------------------------------------------
    // Skupni elementi
    // ---------------------------------------------------------------------

    private static SparkleDot[] CreateSparkles(int count)
    {
        var list = new SparkleDot[count];
        for (var i = 0; i < count; i++)
        {
            var fx = (Math.Sin(i * 12.9898 + 1.3) * 43758.5453) % 1.0;
            var fy = (Math.Sin(i * 78.233 + 4.7) * 24634.6345) % 1.0;
            fx = Math.Abs(fx);
            fy = Math.Abs(fy);
            var size = 5 + (i % 5) * 2.4;
            var speed = 0.6 + (i % 4) * 0.29;
            var phase = i * 1.37;
            list[i] = new SparkleDot(fx * DesignWidth, fy * DesignHeight, size, speed, phase, i % SparklePalette.Length);
        }

        return list;
    }

    private static void DrawBackdrop(DrawingContext ctx, double time, string blobA, string blobB, string accent)
    {
        ctx.FillRectangle(Ui.LinearV("#060A14", "#0E1A31"), new Rect(0, 0, DesignWidth, DesignHeight));
        var drift = Math.Sin(time * 0.3) * 34;
        DrawSoftBlob(ctx, 300 + drift, 140, 560, 380, blobA, 34);
        DrawSoftBlob(ctx, 1330 - drift, 780, 600, 400, blobB, 40);
        DrawSoftBlob(ctx, 800, 40 + Math.Cos(time * 0.25) * 20, 700, 240, accent, 14);
        DrawSparkles(ctx, time, BackdropSparkles, 0.55);
    }

    private static void DrawSoftBlob(
        DrawingContext ctx,
        double cx,
        double cy,
        double rx,
        double ry,
        string hex,
        byte alpha)
    {
        var color = Ui.Color(hex);
        ctx.DrawEllipse(
            new SolidColorBrush(Color.FromArgb(alpha, color.R, color.G, color.B)),
            null,
            new Point(cx, cy),
            rx,
            ry);
    }

    private static void DrawSparkles(DrawingContext ctx, double time, SparkleDot[] dots, double intensity)
    {
        foreach (var dot in dots)
        {
            var twinkle = 0.35 + 0.65 * Math.Abs(Math.Sin(time * dot.Speed + dot.Phase));
            Ui.Sparkle(
                ctx,
                dot.X + Math.Sin(time * 0.5 + dot.Phase) * 14,
                dot.Y + Math.Cos(time * 0.4 + dot.Phase * 1.3) * 10,
                dot.Size * (0.75 + 0.35 * twinkle),
                SparklePalette[dot.ColorIndex],
                intensity * (0.22 + 0.58 * twinkle));
        }
    }

    private static void DrawScreenHeader(DrawingContext ctx, string title, string subtitle)
    {
        Ui.Text(ctx, title, DesignWidth / 2, 28, 40, Ui.Ink, Ui.ExtraBold, TextAlign.Center);
        Ui.RoundRect(ctx, new Rect(DesignWidth / 2 - 46, 80, 92, 3), 2, Ui.Brush(Ui.Gold));
        Ui.Sparkle(ctx, DesignWidth / 2 - 58, 81, 6, Ui.Gold, 0.8);
        Ui.Sparkle(ctx, DesignWidth / 2 + 58, 81, 6, Ui.Gold, 0.8);
        Ui.Text(ctx, subtitle, DesignWidth / 2, 92, 15, Ui.Muted, Ui.Regular, TextAlign.Center);
    }

    private static void DrawHintsLine(DrawingContext ctx, double x, double y, params (string Key, string Label)[] hints)
    {
        foreach (var (key, label) in hints)
        {
            x = DrawHint(ctx, x, y, key, label);
        }
    }

    private static double DrawHint(DrawingContext ctx, double x, double y, string key, string label)
    {
        var keyWidth = Math.Max(30, 16 + key.Length * 9);
        var rect = new Rect(x, y, keyWidth, 26);
        Ui.KeyCap(ctx, rect, key);
        var text = Ui.Format(label, 14, Ui.Brush(Ui.InkSoft), Ui.Medium);
        ctx.DrawText(text, new Point(x + keyWidth + 8, y + 3));
        return x + keyWidth + 8 + text.Width + 24;
    }

    private static void DrawCenteredHints(DrawingContext ctx, double y, params (string Key, string Label)[] hints)
    {
        var widths = new List<(string Key, string Label, double KeyWidth, double LabelWidth)>();
        double total = 0;
        foreach (var (key, label) in hints)
        {
            var keyWidth = Math.Max(30, 16 + key.Length * 9);
            var labelWidth = Ui.Format(label, 14, Ui.Brush(Ui.InkSoft), Ui.Medium).Width;
            widths.Add((key, label, keyWidth, labelWidth));
            total += keyWidth + 8 + labelWidth + 24;
        }

        var x = (DesignWidth - (total - 24)) / 2;
        foreach (var (key, label, keyWidth, _) in widths)
        {
            var rect = new Rect(x, y, keyWidth, 26);
            Ui.KeyCap(ctx, rect, key);
            ctx.DrawText(Ui.Format(label, 14, Ui.Brush(Ui.InkSoft), Ui.Medium), new Point(x + keyWidth + 8, y + 3));
            x += keyWidth + 8 + Ui.Format(label, 14, Ui.Brush(Ui.InkSoft), Ui.Medium).Width + 24;
        }
    }

    private void DrawFloorPanel(DrawingContext ctx, Rect rect, int levelNumber, double tileSize, double dim = 0.55)
    {
        Ui.RoundRect(ctx, rect, 20, Ui.Brush("#0A1120"));
        var inner = rect.Deflate(6);
        using (ctx.PushClip(inner))
        {
            var cols = (int)Math.Ceiling(inner.Width / tileSize);
            var rows = (int)Math.Ceiling(inner.Height / tileSize);
            for (var r = 0; r < rows; r++)
            {
                for (var c = 0; c < cols; c++)
                {
                    var variant = ((c * 73856093) ^ (r * 19349663)) >> 4 & 3;
                    var tile = _assets.Floor(levelNumber, variant);
                    var dest = new Rect(
                        inner.X + c * tileSize - 0.4,
                        inner.Y + r * tileSize - 0.4,
                        tileSize + 0.8,
                        tileSize + 0.8);
                    ctx.DrawImage(tile, dest);
                }
            }

            if (dim > 0.01)
            {
                var alpha = (byte)(Math.Clamp(dim, 0, 1) * 255);
                ctx.FillRectangle(new SolidColorBrush(Color.FromArgb(alpha, 8, 14, 28)), inner);
            }
        }

        Ui.RoundRect(ctx, rect, 20, null, Ui.Brush("#3B4C6B"), 2);
    }

    private static int PreviewThemeForSkin(SkinDefinition skin)
    {
        return Math.Clamp(skin.Tier + 1, 1, 9);
    }

    private void DrawSkinHero(DrawingContext ctx, Rect panel, SkinDefinition skin, double time, double dim, bool locked)
    {
        var theme = PreviewThemeForSkin(skin);
        DrawFloorPanel(ctx, panel, theme, 92, 0.42);

        // učinkujoče iskrice v barvi skina
        var accent = skin.Palette.Accent;
        for (var i = 0; i < 7; i++)
        {
            var angle = time * (0.35 + i * 0.04) + i * 1.7;
            var px = panel.Center.X + Math.Cos(angle) * (panel.Width * 0.34);
            var py = panel.Center.Y + Math.Sin(angle * 1.3) * (panel.Height * 0.32);
            var twinkle = 0.35 + 0.65 * Math.Abs(Math.Sin(time * (1.4 + i * 0.2) + i));
            Ui.Sparkle(ctx, px, py, 5 + (i % 3) * 3, i % 2 == 0 ? accent : "#FFF3B0", 0.25 + 0.5 * twinkle);
        }

        var area = panel.Deflate(36);
        SnakePainter.DrawPreview(ctx, _assets, skin, area, time, columns: 7, rows: 4);

        if (locked)
        {
            using (ctx.PushClip(panel.Deflate(6)))
            {
                ctx.FillRectangle(Ui.Brush("#A6070C18"), panel.Deflate(6));
            }

            var cx = panel.Center.X;
            var cy = panel.Center.Y - 18;
            Ui.Circle(ctx, cx, cy - 8, 44, Ui.Brush("#131E33E6"), Ui.Brush(Ui.MutedDark), 2);
            Ui.LockIcon(ctx, cx - 18, cy - 24, 36, 34, Ui.Muted);
            Ui.Text(
                ctx,
                $"Odkleni z dokončanjem stopnje {skin.UnlockLevel ?? 0}",
                cx,
                panel.Center.Y + 58,
                19,
                Ui.Ink,
                Ui.Bold,
                TextAlign.Center);
        }
    }

    private static void DrawCrown(DrawingContext ctx, double cx, double cy, double width, string color, double alpha = 1.0)
    {
        var h = width * 0.72;
        var left = cx - width / 2;
        var right = cx + width / 2;
        var top = cy - h / 2;
        var bottom = cy + h * 0.42;
        var points = new List<Point>
        {
            new(left, bottom),
            new(left - width * 0.06, top + h * 0.30),
            new(left + width * 0.24, top + h * 0.60),
            new(cx, top - h * 0.06),
            new(right - width * 0.24, top + h * 0.60),
            new(right + width * 0.06, top + h * 0.30),
            new(right, bottom),
        };
        var c = Ui.Color(color);
        var brush = new SolidColorBrush(Color.FromArgb((byte)(Math.Clamp(alpha, 0, 1) * 255), c.R, c.G, c.B));
        Ui.Polygon(ctx, points, brush);
        Ui.Circle(ctx, cx, top + h * 0.62, width * 0.075, Ui.Brush("#EF4444"));
        Ui.Circle(ctx, left + width * 0.26, top + h * 0.74, width * 0.052, Ui.Brush("#38BDF8"));
        Ui.Circle(ctx, right - width * 0.26, top + h * 0.74, width * 0.052, Ui.Brush("#38BDF8"));
        Ui.RoundRect(ctx, new Rect(left - width * 0.04, bottom - h * 0.02, width * 1.08, h * 0.17), 4, brush);
    }

    private static void DrawButton(
        DrawingContext ctx,
        Rect rect,
        string label,
        bool primary,
        bool danger,
        bool hovered)
    {
        IBrush fill;
        IBrush? stroke;
        if (primary)
        {
            fill = Ui.LinearV("#FFE27A", "#F5B700");
            stroke = null;
        }
        else if (danger)
        {
            fill = Ui.LinearV("#FB7185", "#E11D48");
            stroke = null;
        }
        else
        {
            fill = hovered ? Ui.Brush("#233452") : Ui.Brush("#121D32");
            stroke = hovered ? Ui.Brush(Ui.Gold) : Ui.Brush("#3B4C6B");
        }

        Ui.RoundRect(ctx, new Rect(rect.X, rect.Y + 4, rect.Width, rect.Height), 14, Ui.Brush("#55000000"));
        Ui.RoundRect(ctx, rect, 14, fill, stroke, 1.8);
        if (hovered && (primary || danger))
        {
            Ui.RoundRect(ctx, rect.Inflate(3), 16, null, Ui.Brush("#FFF3B090"), 1.5);
        }

        Ui.Text(
            ctx,
            label,
            rect.Center.X,
            rect.Y + rect.Height / 2 - 11,
            17,
            primary ? Ui.DarkInk : Ui.Ink,
            Ui.Bold,
            TextAlign.Center);
    }

    // ---------------------------------------------------------------------
    // Glavni meni
    // ---------------------------------------------------------------------

    private void DrawMainMenu(
        DrawingContext ctx,
        MenuController menu,
        GameController controller,
        double time,
        string? hoveredKey,
        Action<HitRegion> register)
    {
        DrawBackdrop(ctx, time, "#263A5E", "#0E1A31", "#FFD447");

        var profile = menu.Profile;
        var selectedSkin = SkinCatalog.FindById(profile.SelectedSkinId)
            ?? SkinCatalog.GetById(SkinCatalog.StartingSkinId);

        // Leva stran: naslov
        DrawCrown(ctx, 128, 112, 56, Ui.Gold, 0.95);
        Ui.Sparkle(ctx, 176, 92, 9, Ui.GoldLight, 0.85);
        Ui.Text(
            ctx,
            "KAČA",
            88,
            104,
            122,
            Ui.Gold,
            Ui.ExtraBold,
            brush: Ui.LinearV("#FFF5C2", "#F5B700"),
            shadow: "#000000B0");
        Ui.Text(ctx, "Kraljevska pot", 98, 278, 32, Ui.Ink, Ui.SemiBold);
        Ui.RoundRect(ctx, new Rect(98, 326, 150, 3), 2, Ui.Brush(Ui.Gold));
        Ui.Text(
            ctx,
            "Vodi kačo skozi devet kraljestev, pojej vsa jabolka in premagaj Zmaja na prestolu.",
            98,
            344,
            16,
            Ui.InkSoft,
            Ui.Regular,
            maxWidth: 520);

        // Meni
        var menuX = 92;
        var menuY = 396;
        var itemWidth = 460;
        var itemHeight = 54;
        var step = 60;
        for (var i = 0; i < MainLabels.Length; i++)
        {
            var rect = new Rect(menuX, menuY + i * step, itemWidth, itemHeight);
            var selected = menu.MainMenuIndex == i;
            var hovered = hoveredKey == $"main:{i}";
            if (selected)
            {
                Ui.RoundRect(ctx, new Rect(rect.X, rect.Y + 4, rect.Width, rect.Height), 15, Ui.Brush("#55000000"));
                Ui.RoundRect(ctx, rect, 15, Ui.LinearH("#FFE27A", "#F5B700"), null);
                Ui.Text(ctx, MainLabels[i], rect.X + 46, rect.Y + 12, 21, Ui.DarkInk, Ui.Bold);
                Ui.Text(
                    ctx,
                    MainHints[i],
                    rect.Right - 18,
                    rect.Y + 18,
                    12.5,
                    "#4A3608",
                    Ui.Medium,
                    TextAlign.Right);
            }
            else
            {
                var fill = hovered ? Ui.Brush("#1E2E4CE6") : Ui.Brush("#111C31D9");
                var stroke = hovered ? Ui.Brush("#FFD447CC") : Ui.Brush("#2B3A54");
                Ui.RoundRect(ctx, rect, 15, fill, stroke, hovered ? 1.8 : 1.2);
                Ui.Circle(ctx, rect.X + 26, rect.Center.Y, hovered ? 5.5 : 4, Ui.Brush(hovered ? Ui.Gold : "#4B5D7C"));
                Ui.Text(ctx, MainLabels[i], rect.X + 46, rect.Y + 12, 21, Ui.Ink, Ui.SemiBold);
            }

            register(new HitRegion($"main:{i}", rect, GameCommand.Confirm, HoverKind.MainMenu, i));
        }

        // Povzetek napredka in opozorila
        var completed = profile.CompletedLevels.Count;
        var skins = profile.UnlockedSkins.Count;
        var totalBest = profile.BestScores.Values.Sum();
        Ui.Text(
            ctx,
            $"Dokončano: {completed}/{LevelCatalog.Count} stopenj  ·  Skini: {skins}/{SkinCatalog.All.Length}  ·  Skupaj točk: {Ui.FormatNumber(totalBest)}",
            98,
            760,
            14,
            Ui.InkSoft,
            Ui.Medium,
            maxWidth: 530);

        if (!string.IsNullOrWhiteSpace(menu.Notice))
        {
            Ui.Text(ctx, menu.Notice, 98, 786, 14, Ui.Amber, Ui.Medium, maxWidth: 530);
        }

        if (menu.CorruptionRecovered)
        {
            Ui.Text(ctx, MenuController.CorruptProfileNotice, 98, 812, 13, Ui.Muted, Ui.Medium, maxWidth: 530);
            if (!string.IsNullOrWhiteSpace(menu.CorruptionBackupName))
            {
                Ui.Text(ctx, $"Varnostna kopija: {menu.CorruptionBackupName}", 98, 832, 12.5, Ui.MutedDark, Ui.Regular, maxWidth: 530);
            }
        }

        DrawHintsLine(
            ctx,
            92,
            852,
            ("↑↓", "izbira"),
            ("Enter", "potrdi"),
            ("Q", "izhod"),
            ("F11", "celoten zaslon"));

        // Desna stran: predogled izbranega skina
        var card = new Rect(664, 84, 868, 708);
        Ui.RoundRect(ctx, new Rect(card.X, card.Y + 8, card.Width, card.Height), 28, Ui.Brush("#55000000"));
        Ui.RoundRect(ctx, card, 28, Ui.LinearV("#1B2B46F2", "#0B1426F7"), Ui.Brush("#3B4C6B"), 2);
        Ui.RoundRect(ctx, card.Deflate(7), 22, null, Ui.Brush("#FFD44738"), 1.2);

        Ui.Text(ctx, "IZBRANI SKIN", card.X + 30, card.Y + 24, 12, Ui.Gold, Ui.Bold);
        Ui.Text(ctx, selectedSkin.Name, card.Right - 30, card.Y + 18, 19, Ui.Ink, Ui.Bold, TextAlign.Right);

        var panel = new Rect(card.X + 24, card.Y + 56, card.Width - 48, 492);
        DrawSkinHero(ctx, panel, selectedSkin, time, 0.42, locked: false);

        Ui.Text(ctx, selectedSkin.Name, card.X + 30, card.Y + 570, 26, Ui.Ink, Ui.Bold);
        Ui.Text(
            ctx,
            $"Nivo {selectedSkin.Tier}  ·  {EffectName(selectedSkin.Effect)}",
            card.Right - 30,
            card.Y + 578,
            13.5,
            Ui.Gold,
            Ui.Medium,
            TextAlign.Right);
        Ui.Text(
            ctx,
            selectedSkin.Description,
            card.X + 30,
            card.Y + 612,
            15,
            Ui.InkSoft,
            Ui.Regular,
            maxWidth: card.Width - 60);
        Ui.Text(
            ctx,
            selectedSkin.UnlockLevel is null
                ? "Odklenjeno od začetka"
                : $"Odklenjeno z dokončanjem stopnje {selectedSkin.UnlockLevel}",
            card.X + 30,
            card.Y + 664,
            13,
            Ui.Muted,
            Ui.Medium);
    }

    // ---------------------------------------------------------------------
    // Izbira stopnje
    // ---------------------------------------------------------------------

    private void DrawLevelSelect(
        DrawingContext ctx,
        MenuController menu,
        double time,
        string? hoveredKey,
        Action<HitRegion> register)
    {
        var profile = menu.Profile;
        const double cardW = 420;
        const double cardH = 214;
        const double gapX = 24;
        const double gapY = 22;
        const double startX = (DesignWidth - (3 * cardW + 2 * gapX)) / 2;
        const double startY = 122;

        for (var i = 0; i < LevelCatalog.Count; i++)
        {
            var level = i + 1;
            var definition = LevelCatalog.Get(level);
            var rect = new Rect(
                startX + (i % 3) * (cardW + gapX),
                startY + (i / 3) * (cardH + gapY),
                cardW,
                cardH);
            var selected = menu.LevelIndex == i;
            var hovered = hoveredKey == $"level:{i}";
            var completed = profile.CompletedLevels.Contains(level);
            var unlocked = profile.UnlockedLevels.Contains(level);
            int? best = profile.BestScores.TryGetValue(level, out var value) ? value : null;

            Ui.RoundRect(ctx, new Rect(rect.X, rect.Y + 5, rect.Width, rect.Height), 22, Ui.Brush("#55000000"));
            var fill = selected
                ? Ui.LinearV("#22375A", "#111D35")
                : Ui.Brush("#0F1A2EE6");
            var stroke = selected
                ? Ui.Brush(Ui.Gold)
                : hovered
                    ? Ui.Brush("#FFD447AA")
                    : Ui.Brush("#2A3852");
            Ui.RoundRect(ctx, rect, 22, fill, stroke, selected ? 2.6 : hovered ? 1.8 : 1.3);

            // sličica teme
            var thumb = new Rect(rect.X + 16, rect.Y + 16, 112, 112);
            DrawFloorThumb(ctx, thumb, level, unlocked);

            // besedilo
            var tx = rect.X + 144;
            Ui.Text(ctx, $"STOPNJA {level}", tx, rect.Y + 18, 12, selected ? Ui.Gold : Ui.Muted, Ui.Bold);
            Ui.Text(ctx, definition.Name, tx, rect.Y + 36, 22, unlocked ? Ui.Ink : Ui.MutedDark, Ui.Bold, maxWidth: 256);
            Ui.Text(
                ctx,
                $"{definition.Width}×{definition.Height}  ·  {definition.SpeedHz} Hz  ·  {definition.ApplesToWin} jabolk",
                tx,
                rect.Y + 70,
                12.5,
                Ui.Muted,
                Ui.Medium,
                maxWidth: 258);

            if (completed)
            {
                Ui.Text(ctx, $"✓ Najbolje: {Ui.FormatNumber(best ?? 0)}", tx, rect.Y + 96, 14, Ui.Green, Ui.SemiBold);
            }
            else if (unlocked)
            {
                Ui.Text(ctx, "Odklenjeno — pripravljeno na igro", tx, rect.Y + 96, 13.5, Ui.Cyan, Ui.SemiBold, maxWidth: 258);
            }
            else
            {
                Ui.Text(ctx, $"Zaklenjeno — dokonči stopnjo {level - 1}", tx, rect.Y + 96, 13, Ui.MutedDark, Ui.Medium, maxWidth: 258);
            }

            Ui.Text(
                ctx,
                DescribeMechanicsShort(definition.Mechanics, definition.Edge),
                rect.X + 18,
                rect.Bottom - 42,
                12.5,
                unlocked ? Ui.InkSoft : Ui.MutedDark,
                Ui.Regular,
                maxWidth: cardW - 36);

            // statusna značka
            var badgeX = rect.Right - 28;
            var badgeY = rect.Y + 28;
            if (completed)
            {
                Ui.Circle(ctx, badgeX, badgeY, 13, Ui.Brush("#14532D"), Ui.Brush(Ui.Green), 1.8);
                Ui.Check(ctx, badgeX, badgeY, 13, Ui.Green, 2.6);
            }
            else if (!unlocked)
            {
                Ui.Circle(ctx, badgeX, badgeY, 13, Ui.Brush("#111827"), Ui.Brush("#334155"), 1.5);
                Ui.LockIcon(ctx, badgeX - 6.5, badgeY - 8.5, 13, 13, Ui.MutedDark);
            }
            else
            {
                var pulse = 0.5 + 0.5 * Math.Sin(time * 4.0 + i);
                Ui.Circle(ctx, badgeX, badgeY, 7 + pulse * 1.5, null, Ui.Brush(Ui.Gold), 2);
                Ui.Circle(ctx, badgeX, badgeY, 3.5, Ui.Brush(Ui.Gold));
            }

            if (selected)
            {
                Ui.Sparkle(ctx, rect.X + 12, rect.Y + 12, 8, Ui.Gold, 0.9);
                Ui.Sparkle(ctx, rect.Right - 12, rect.Bottom - 10, 6, Ui.Gold, 0.7);
            }

            register(new HitRegion($"level:{i}", rect, GameCommand.Confirm, HoverKind.Level, i));
        }

        if (!string.IsNullOrWhiteSpace(menu.Notice))
        {
            var noticeRect = new Rect(DesignWidth / 2 - 230, 814, 460, 34);
            Ui.RoundRect(ctx, noticeRect, 12, Ui.Brush("#3A2A10E6"), Ui.Brush("#F59E0B99"), 1.2);
            Ui.Text(ctx, menu.Notice, DesignWidth / 2, 821, 14, Ui.Amber, Ui.SemiBold, TextAlign.Center);
        }

        DrawCenteredHints(
            ctx,
            854,
            ("↑↓←→", "izbira"),
            ("Enter", "začni"),
            ("Esc", "nazaj"),
            ("F11", "celoten zaslon"));
    }

    private void DrawFloorThumb(DrawingContext ctx, Rect rect, int level, bool unlocked)
    {
        Ui.RoundRect(ctx, rect, 14, Ui.Brush("#0A1120"));
        var inner = rect.Deflate(4);
        using (ctx.PushClip(inner))
        {
            const double tile = 52;
            for (var r = 0; r < 3; r++)
            {
                for (var c = 0; c < 3; c++)
                {
                    var variant = ((c * 73856093) ^ (r * 19349663)) >> 4 & 3;
                    ctx.DrawImage(
                        _assets.Floor(level, variant),
                        new Rect(inner.X + c * tile - 0.4, inner.Y + r * tile - 0.4, tile + 0.8, tile + 0.8));
                }
            }

            if (!unlocked)
            {
                ctx.FillRectangle(Ui.Brush("#B8070C18"), inner);
            }
            else
            {
                ctx.FillRectangle(Ui.Brush("#1A08101C"), inner);
            }
        }

        Ui.RoundRect(ctx, rect, 14, null, Ui.Brush("#3B4C6B"), 1.5);

        var icon = _assets.Get("apple");
        DrawBitmapCentered(ctx, icon, new Rect(rect.Center.X - 22, rect.Center.Y - 22, 44, 44));
        if (!unlocked)
        {
            Ui.Circle(ctx, rect.Center.X, rect.Center.Y, 26, Ui.Brush("#0B1322D9"), Ui.Brush("#334155"), 1.5);
            Ui.LockIcon(ctx, rect.Center.X - 12, rect.Center.Y - 16, 24, 24, Ui.Muted);
        }
    }

    private static string DescribeMechanicsShort(MechanicSet mechanics, EdgeBehavior edge)
    {
        var parts = new List<string>();
        if (edge == EdgeBehavior.Wrap)
        {
            parts.Add("prehodni robovi");
        }

        if (mechanics.RockCount > 0)
        {
            parts.Add($"skale {mechanics.RockCount}");
        }

        if (mechanics.PortalPairs > 0)
        {
            parts.Add("portali");
        }

        if (mechanics.Fog)
        {
            parts.Add("megla");
        }

        if (mechanics.HasIce)
        {
            parts.Add("led");
        }

        if (mechanics.HasFireVents)
        {
            parts.Add("ognjene odprtine");
        }

        if (mechanics.HasGuards)
        {
            parts.Add("stražarja");
        }

        if (mechanics.Dragon)
        {
            parts.Add("Zmaj");
        }

        return parts.Count == 0 ? "brez posebnosti" : string.Join(" · ", parts);
    }

    // ---------------------------------------------------------------------
    // Izbira skina
    // ---------------------------------------------------------------------

    private void DrawSkinSelect(
        DrawingContext ctx,
        MenuController menu,
        double time,
        string? hoveredKey,
        Action<HitRegion> register)
    {
        var profile = menu.Profile;

        // levi seznam
        var listPanel = new Rect(44, 118, 564, 706);
        Ui.RoundRect(ctx, new Rect(listPanel.X, listPanel.Y + 5, listPanel.Width, listPanel.Height), 24, Ui.Brush("#44000000"));
        Ui.RoundRect(ctx, listPanel, 24, Ui.LinearV("#152139F0", "#0A1324F5"), Ui.Brush("#2A3852"), 1.5);

        var rowX = listPanel.X + 12;
        var rowY = listPanel.Y + 14;
        const double rowW = 540;
        const double rowH = 60;
        const double rowStep = 67;

        for (var i = 0; i < SkinCatalog.All.Length; i++)
        {
            var skin = SkinCatalog.All[i];
            var rect = new Rect(rowX, rowY + i * rowStep, rowW, rowH);
            var selected = menu.SkinIndex == i;
            var hovered = hoveredKey == $"skin:{i}";
            var unlocked = profile.UnlockedSkins.Contains(skin.Id);
            var active = string.Equals(profile.SelectedSkinId, skin.Id, StringComparison.Ordinal);

            if (selected)
            {
                Ui.RoundRect(ctx, new Rect(rect.X, rect.Y + 3, rect.Width, rect.Height), 15, Ui.Brush("#44000000"));
                Ui.RoundRect(ctx, rect, 15, Ui.LinearH("#FFE27A", "#F5B700"), null);
            }
            else
            {
                Ui.RoundRect(
                    ctx,
                    rect,
                    15,
                    hovered ? Ui.Brush("#1F3050F0") : Ui.Brush("#101B30D9"),
                    hovered ? Ui.Brush("#FFD447CC") : Ui.Brush("#25334C"),
                    hovered ? 1.8 : 1.1);
            }

            var textMain = selected ? Ui.DarkInk : unlocked ? Ui.Ink : Ui.MutedDark;
            var textSub = selected ? "#4A3608" : unlocked ? Ui.Muted : Ui.MutedDark;

            // nivo
            var tierRect = new Rect(rect.X + 12, rect.Y + 14, 32, 32);
            Ui.RoundRect(ctx, tierRect, 10, selected ? Ui.Brush("#00000026") : Ui.Brush("#0B1322"), selected ? null : Ui.Brush("#2B3A54"), 1.2);
            Ui.Text(ctx, skin.Tier.ToString(System.Globalization.CultureInfo.InvariantCulture), tierRect.Center.X, tierRect.Y + 6, 15, selected ? Ui.DarkInk : Ui.Gold, Ui.Bold, TextAlign.Center);

            Ui.Text(ctx, skin.Name, rect.X + 56, rect.Y + 8, 18.5, textMain, Ui.Bold);
            var sub = unlocked
                ? EffectName(skin.Effect)
                : $"Zaklenjeno · dokonči stopnjo {skin.UnlockLevel ?? 0}";
            Ui.Text(ctx, sub, rect.X + 56, rect.Y + 35, 12, textSub, Ui.Medium);

            // sličica glave
            SnakePainter.DrawHeadIcon(ctx, _assets, skin, rect.X + 392, rect.Center.Y, 38);

            // status
            if (active)
            {
                var pill = new Rect(rect.Right - 92, rect.Center.Y - 12, 78, 24);
                Ui.RoundRect(ctx, pill, 12, selected ? Ui.Brush("#1B1504") : Ui.Brush("#14532D"), selected ? null : Ui.Brush(Ui.Green), 1.4);
                Ui.Text(ctx, "AKTIVEN", pill.Center.X, pill.Y + 4, 10.5, selected ? Ui.Gold : Ui.Green, Ui.Bold, TextAlign.Center);
            }
            else if (!unlocked)
            {
                Ui.LockIcon(ctx, rect.Right - 44, rect.Center.Y - 11, 18, 18, selected ? "#6B4E0A" : Ui.MutedDark);
            }
            else
            {
                Ui.Circle(ctx, rect.Right - 34, rect.Center.Y, 7, null, Ui.Brush(selected ? Ui.DarkInk : Ui.Cyan), 2);
            }

            register(new HitRegion($"skin:{i}", rect, GameCommand.Confirm, HoverKind.Skin, i));
        }

        // desna stran: predogled
        var previewPanel = new Rect(632, 118, 924, 706);
        var selectedIndex = Math.Clamp(menu.SkinIndex, 0, SkinCatalog.All.Length - 1);
        var selectedSkin = SkinCatalog.All[selectedIndex];
        var selectedUnlocked = profile.UnlockedSkins.Contains(selectedSkin.Id);
        var selectedActive = string.Equals(profile.SelectedSkinId, selectedSkin.Id, StringComparison.Ordinal);

        Ui.RoundRect(ctx, new Rect(previewPanel.X, previewPanel.Y + 6, previewPanel.Width, previewPanel.Height), 26, Ui.Brush("#44000000"));
        Ui.RoundRect(ctx, previewPanel, 26, Ui.LinearV("#182740F2", "#0A1324F7"), Ui.Brush("#3B4C6B"), 2);
        Ui.RoundRect(ctx, previewPanel.Deflate(7), 20, null, Ui.Brush($"{selectedSkin.Palette.Accent}55"), 1.4);

        Ui.Text(ctx, "PREDOGLED", previewPanel.X + 28, previewPanel.Y + 22, 12, Ui.Gold, Ui.Bold);
        var statusText = selectedActive ? "TRENUTNO IZBRAN" : selectedUnlocked ? "ODKLENJEN" : "ZAKLENJEN";
        var statusColor = selectedActive ? Ui.Green : selectedUnlocked ? Ui.Cyan : Ui.Muted;
        Ui.RoundRect(
            ctx,
            new Rect(previewPanel.Right - 178, previewPanel.Y + 16, 150, 28),
            14,
            Ui.Brush("#0B1322"),
            Ui.Brush($"{statusColor}AA"),
            1.2);
        Ui.Text(ctx, statusText, previewPanel.Right - 103, previewPanel.Y + 22, 11.5, statusColor, Ui.Bold, TextAlign.Center);

        var heroPanel = new Rect(previewPanel.X + 24, previewPanel.Y + 56, previewPanel.Width - 48, 464);
        DrawSkinHero(ctx, heroPanel, selectedSkin, time, 0.42, locked: !selectedUnlocked);

        Ui.Text(ctx, selectedSkin.Name, previewPanel.X + 30, previewPanel.Y + 536, 30, Ui.Ink, Ui.Bold);
        Ui.Text(
            ctx,
            $"Nivo {selectedSkin.Tier}  ·  {EffectName(selectedSkin.Effect)}",
            previewPanel.Right - 30,
            previewPanel.Y + 546,
            14.5,
            Ui.Gold,
            Ui.Medium,
            TextAlign.Right);
        Ui.Text(
            ctx,
            selectedSkin.Description,
            previewPanel.X + 30,
            previewPanel.Y + 584,
            16,
            Ui.InkSoft,
            Ui.Regular,
            maxWidth: previewPanel.Width - 60);

        var unlockLine = selectedUnlocked
            ? (selectedActive ? "Ta skin je trenutno izbran za igro." : "Skin je odklenjen — pritisni Enter ali klikni za izbiro.")
            : $"Odkleni ga z dokončanjem stopnje {selectedSkin.UnlockLevel ?? 0}.";
        Ui.Text(
            ctx,
            unlockLine,
            previewPanel.X + 30,
            previewPanel.Y + 654,
            14,
            selectedUnlocked ? Ui.Green : Ui.Amber,
            Ui.SemiBold);

        if (!string.IsNullOrWhiteSpace(menu.Notice))
        {
            Ui.Text(ctx, menu.Notice, previewPanel.X + 30, previewPanel.Y + 678, 12.5, Ui.Amber, Ui.Medium, maxWidth: previewPanel.Width - 60);
        }

        DrawCenteredHints(
            ctx,
            852,
            ("↑↓", "izbira"),
            ("Enter", "izberi skin"),
            ("Esc", "nazaj"),
            ("F11", "celoten zaslon"));
    }

    // ---------------------------------------------------------------------
    // Kako igrati
    // ---------------------------------------------------------------------

    private void DrawHowToPlay(DrawingContext ctx, double time, string? hoveredKey, Action<HitRegion> register)
    {
        var leftCard = new Rect(60, 122, 710, 674);
        var rightCard = new Rect(800, 122, 740, 674);
        DrawCard(ctx, leftCard);
        DrawCard(ctx, rightCard);

        Ui.Text(ctx, "Tipke", leftCard.X + 32, leftCard.Y + 24, 22, Ui.Gold, Ui.Bold);
        Ui.RoundRect(ctx, new Rect(leftCard.X + 32, leftCard.Y + 60, 60, 3), 2, Ui.Brush(Ui.Gold));

        var keyRows = new (string Key, string Label)[]
        {
            ("↑ ↓ ← →", "Premikanje kače (tudi W A S D)"),
            ("P", "Pavza in nadaljevanje igre"),
            ("R", "Ponovni zagon po koncu ali med pavzo"),
            ("Esc", "Nazaj v glavni meni / prekliči"),
            ("Enter", "Potrdi izbiro (tudi preslednica)"),
            ("Q", "Takojšen izhod iz igre"),
            ("F11", "Preklop celotnega zaslona in okna"),
            ("Miška", "Lebdenje izbere, klik potrdi"),
        };

        for (var i = 0; i < keyRows.Length; i++)
        {
            var y = leftCard.Y + 88 + i * 66;
            var keyWidth = Math.Max(46, 26 + keyRows[i].Key.Length * 10);
            Ui.KeyCap(ctx, new Rect(leftCard.X + 32, y, keyWidth, 34), keyRows[i].Key);
            Ui.Text(ctx, keyRows[i].Label, leftCard.X + 32 + keyWidth + 18, y + 5, 16.5, Ui.InkSoft, Ui.Medium, maxWidth: 610 - keyWidth);
        }

        Ui.Text(ctx, "Pravila in posebnosti", rightCard.X + 32, rightCard.Y + 24, 22, Ui.Gold, Ui.Bold);
        Ui.RoundRect(ctx, new Rect(rightCard.X + 32, rightCard.Y + 60, 60, 3), 2, Ui.Brush(Ui.Gold));
        Ui.Text(
            ctx,
            "Cilj: pojej vsa jabolka, preden trčiš v rob, skalo, lastno telo ali nevarnost. Vsako jabolko prinese 10 × številka stopnje točk, zmaga pa bonus 50 × številka stopnje.",
            rightCard.X + 32,
            rightCard.Y + 82,
            15,
            Ui.InkSoft,
            Ui.Regular,
            maxWidth: rightCard.Width - 64);

        var mechanics = new (string Icon, string Title, string Text)[]
        {
            ("apple", "Jabolko", "Vedno je eno na plošči; ko ga poješ, se prikaže novo."),
            ("rock:0", "Skala", "Trk v skalo pomeni konec poskusa."),
            ("portal:a", "Portali", "Vstopna in izstopna točka iste barve te preneseta; če je izstop zaseden, je konec."),
            ("ice", "Led", "Na ledenih poljih kača v enem ticku naredi dva koraka (zdrs)."),
            ("vent:warning", "Ognjene odprtine", "Cikel: mirno → opozorilo → izbruh (smrtonosen) → ohlajanje."),
            ("guard", "Stražar", "Patruljira po zanki; po milostnem času je trk z njim usoden."),
            ("fog:0", "Megla", "Vidiš le do razdalje 4 od glave; skale si zapomniš."),
        };

        var rowY = rightCard.Y + 168;
        foreach (var (icon, title, text) in mechanics)
        {
            var iconRect = new Rect(rightCard.X + 34, rowY, 38, 38);
            Ui.RoundRect(ctx, iconRect, 10, Ui.Brush("#0B1322"), Ui.Brush("#2B3A54"), 1);
            DrawBitmapCentered(ctx, _assets.Get(icon), iconRect.Deflate(5));
            Ui.Text(ctx, title, rightCard.X + 86, rowY - 1, 16, Ui.Ink, Ui.SemiBold);
            Ui.Text(ctx, text, rightCard.X + 86, rowY + 21, 12.5, Ui.Muted, Ui.Regular, maxWidth: rightCard.Width - 118);
            rowY += 62;
        }

        var backButton = new Rect(DesignWidth / 2 - 120, 812, 240, 44);
        DrawButton(ctx, backButton, "Nazaj  (Enter / Esc)", false, false, hoveredKey == "btn:back");
        register(new HitRegion("btn:back", backButton, GameCommand.Back));

        Ui.Text(ctx, "Nasvet: skini so samo kozmetični — ne vplivajo na hitrost ali pravila.", DesignWidth / 2, 864, 12.5, Ui.MutedDark, Ui.Regular, TextAlign.Center);
    }

    private static void DrawCard(DrawingContext ctx, Rect rect)
    {
        Ui.RoundRect(ctx, new Rect(rect.X, rect.Y + 6, rect.Width, rect.Height), 24, Ui.Brush("#44000000"));
        Ui.RoundRect(ctx, rect, 24, Ui.LinearV("#16233CF2", "#0A1324F7"), Ui.Brush("#2A3852"), 1.5);
    }

    // ---------------------------------------------------------------------
    // Potrditev ponastavitve
    // ---------------------------------------------------------------------

    private void DrawConfirmReset(DrawingContext ctx, string? hoveredKey, Action<HitRegion> register)
    {
        var card = new Rect(410, 206, 780, 488);
        Ui.RoundRect(ctx, new Rect(card.X, card.Y + 10, card.Width, card.Height), 28, Ui.Brush("#66000000"));
        Ui.RoundRect(ctx, card, 28, Ui.LinearV("#241A2EFA", "#0B1322FC"), Ui.Brush(Ui.Red), 2);

        Ui.Circle(ctx, DesignWidth / 2, card.Y + 72, 34, Ui.Brush("#3B161C"), Ui.Brush(Ui.Red), 2.5);
        Ui.Text(ctx, "!", DesignWidth / 2, card.Y + 42, 42, Ui.Red, Ui.ExtraBold, TextAlign.Center);

        Ui.Text(ctx, "Ponastavi napredek?", DesignWidth / 2, card.Y + 122, 36, Ui.Ink, Ui.ExtraBold, TextAlign.Center);
        Ui.Text(
            ctx,
            "Dokončane stopnje, najboljši rezultati in odklenjeni skini bodo izgubljeni.\nTega dejanja ni mogoče razveljaviti.",
            DesignWidth / 2,
            card.Y + 186,
            17,
            Ui.InkSoft,
            Ui.Regular,
            TextAlign.Center,
            maxWidth: card.Width - 100);

        Ui.Text(
            ctx,
            "Če želiš le prekiniti, pritisni Esc ali klikni Prekliči.",
            DesignWidth / 2,
            card.Y + 266,
            14,
            Ui.Muted,
            Ui.Regular,
            TextAlign.Center);

        var cancel = new Rect(card.X + 64, card.Bottom - 124, 300, 54);
        var confirm = new Rect(card.Right - 364, card.Bottom - 124, 300, 54);
        DrawButton(ctx, cancel, "Prekliči  (Esc)", false, false, hoveredKey == "btn:cancel");
        DrawButton(ctx, confirm, "Ponastavi  (Enter)", false, true, hoveredKey == "btn:reset");
        register(new HitRegion("btn:cancel", cancel, GameCommand.Back));
        register(new HitRegion("btn:reset", confirm, GameCommand.Confirm));

        DrawCenteredHints(ctx, 760, ("Enter", "potrdi ponastavitev"), ("Esc", "prekliči"));
    }

    // ---------------------------------------------------------------------
    // Stopnja dokončana
    // ---------------------------------------------------------------------

    private void DrawLevelComplete(
        DrawingContext ctx,
        MenuController menu,
        double time,
        string? hoveredKey,
        Action<HitRegion> register)
    {
        var level = menu.CompletionLevel ?? 1;
        var definition = LevelCatalog.Get(level);
        var profile = menu.Profile;
        var best = profile.BestScores.TryGetValue(level, out var value) ? value : menu.CompletionScore;

        DrawCelebration(ctx, level, time);

        var card = new Rect(430, 78, 740, 744);
        Ui.RoundRect(ctx, new Rect(card.X, card.Y + 10, card.Width, card.Height), 30, Ui.Brush("#66000000"));
        Ui.RoundRect(ctx, card, 30, Ui.LinearV("#1B2A45FA", "#0A1322FC"), Ui.Brush("#3B4C6B"), 2);
        Ui.RoundRect(ctx, card.Deflate(8), 24, null, Ui.Brush("#FFD44744"), 1.3);

        DrawCrown(ctx, DesignWidth / 2, card.Y + 58, 62, Ui.Gold, 0.95);
        Ui.Sparkle(ctx, DesignWidth / 2 - 52, card.Y + 48, 8, Ui.GoldLight, 0.8);
        Ui.Sparkle(ctx, DesignWidth / 2 + 52, card.Y + 48, 8, Ui.GoldLight, 0.8);

        Ui.Text(ctx, $"STOPNJA {level} DOKONČANA", DesignWidth / 2, card.Y + 96, 15, Ui.Gold, Ui.Bold, TextAlign.Center);
        Ui.Text(ctx, definition.Name, DesignWidth / 2, card.Y + 122, 42, Ui.Ink, Ui.ExtraBold, TextAlign.Center);

        // rezultat
        Ui.Text(ctx, "TOČKE", DesignWidth / 2, card.Y + 190, 12, Ui.Muted, Ui.Bold, TextAlign.Center);
        Ui.Text(
            ctx,
            Ui.FormatNumber(menu.CompletionScore),
            DesignWidth / 2,
            card.Y + 206,
            74,
            Ui.Gold,
            Ui.ExtraBold,
            TextAlign.Center,
            brush: Ui.LinearV("#FFF5C2", "#F5B700"),
            shadow: "#00000099");

        if (menu.CompletionNewBest)
        {
            var pill = new Rect(DesignWidth / 2 - 168, card.Y + 306, 336, 34);
            Ui.RoundRect(ctx, pill, 17, Ui.Brush("#3B2F0A"), Ui.Brush(Ui.Gold), 1.4);
            Ui.Text(ctx, "★ NOVI NAJBOLJŠI REZULTAT ★", pill.Center.X, pill.Y + 8, 13, Ui.GoldLight, Ui.Bold, TextAlign.Center);
            if (menu.CompletionPreviousBest is { } previous && previous > 0)
            {
                Ui.Text(ctx, $"Prejšnji rekord: {Ui.FormatNumber(previous)}", DesignWidth / 2, card.Y + 348, 13, Ui.Muted, Ui.Medium, TextAlign.Center);
            }
        }
        else
        {
            Ui.Text(ctx, $"Najboljši rezultat: {Ui.FormatNumber(best)}", DesignWidth / 2, card.Y + 318, 15, Ui.InkSoft, Ui.Medium, TextAlign.Center);
        }

        // odklenitve
        var y = card.Y + 374;
        var unlockedSkins = menu.CompletionUnlockedSkins;
        var unlockedLevels = menu.CompletionUnlockedLevels;
        if (unlockedSkins.Count > 0 || unlockedLevels.Count > 0)
        {
            var panel = new Rect(card.X + 44, y, card.Width - 88, 168);
            Ui.RoundRect(ctx, panel, 18, Ui.Brush("#0B1322B3"), Ui.Brush("#2B3A54"), 1.2);
            var rowY = panel.Y + 14;
            foreach (var skinId in unlockedSkins.Take(1))
            {
                var skin = SkinCatalog.GetById(skinId);
                Ui.Text(ctx, "ODKLENJEN SKIN", panel.X + 20, rowY, 10.5, Ui.Green, Ui.Bold);
                Ui.Text(ctx, skin.Name, panel.X + 20, rowY + 16, 21, Ui.Ink, Ui.Bold);
                Ui.Text(ctx, EffectName(skin.Effect), panel.X + 20, rowY + 44, 12, Ui.Muted, Ui.Medium);
                var mini = new Rect(panel.Right - 268, rowY - 2, 252, 74);
                Ui.RoundRect(ctx, mini, 12, Ui.Brush("#0B1322B3"), Ui.Brush("#2B3A54"), 1);
                SnakePainter.DrawPreview(ctx, _assets, skin, mini.Deflate(6), time, columns: 5, rows: 2);
                rowY += 86;
            }

            foreach (var nextLevel in unlockedLevels.Take(1))
            {
                var nextDef = LevelCatalog.Get(nextLevel);
                Ui.Text(ctx, "ODKLENJENA STOPNJA", panel.X + 20, rowY, 10.5, Ui.Cyan, Ui.Bold);
                Ui.Text(ctx, $"{nextLevel} — {nextDef.Name}", panel.X + 20, rowY + 16, 18, Ui.Ink, Ui.SemiBold);
                rowY += 56;
            }
        }
        else
        {
            Ui.Text(ctx, "Vse stopnje in skini so že odklenjeni.", DesignWidth / 2, y + 10, 14, Ui.Muted, Ui.Medium, TextAlign.Center);
        }

        if (!string.IsNullOrWhiteSpace(menu.CompletionWarning))
        {
            Ui.Text(
                ctx,
                $"Opozorilo: napredka ni bilo mogoče shraniti ({menu.CompletionWarning})",
                DesignWidth / 2,
                card.Bottom - 148,
                12.5,
                Ui.Amber,
                Ui.Medium,
                TextAlign.Center,
                maxWidth: card.Width - 80);
        }

        // gumbi
        var buttonY = card.Bottom - 86;
        var hasNext = level < LevelCatalog.Count;
        if (hasNext)
        {
            var next = new Rect(card.X + 44, buttonY, 208, 52);
            var retry = new Rect(card.X + 266, buttonY, 200, 52);
            var menuButton = new Rect(card.Right - 44 - 208, buttonY, 208, 52);
            DrawButton(ctx, next, "Naprej  (Enter)", true, false, hoveredKey == "btn:next");
            DrawButton(ctx, retry, "Znova  (R)", false, false, hoveredKey == "btn:retry");
            DrawButton(ctx, menuButton, "Meni  (Esc)", false, false, hoveredKey == "btn:menu");
            register(new HitRegion("btn:next", next, GameCommand.Confirm));
            register(new HitRegion("btn:retry", retry, GameCommand.Restart));
            register(new HitRegion("btn:menu", menuButton, GameCommand.Back));
        }
        else
        {
            var retry = new Rect(DesignWidth / 2 - 224, buttonY, 216, 52);
            var menuButton = new Rect(DesignWidth / 2 + 8, buttonY, 216, 52);
            DrawButton(ctx, retry, "Znova  (R)", false, false, hoveredKey == "btn:retry");
            DrawButton(ctx, menuButton, "Meni  (Esc)", true, false, hoveredKey == "btn:menu");
            register(new HitRegion("btn:retry", retry, GameCommand.Restart));
            register(new HitRegion("btn:menu", menuButton, GameCommand.Back));
        }

        DrawCenteredHints(ctx, 854, ("Enter", "naprej"), ("R", "ponovi stopnjo"), ("Esc", "glavni meni"));
    }

    private void DrawCelebration(DrawingContext ctx, int level, double time)
    {
        // ozadje s tlemi teme stopnje, zatemnjeno
        var bounds = new Rect(0, 0, DesignWidth, DesignHeight);
        ctx.FillRectangle(Ui.Brush("#070B16"), bounds);
        using (ctx.PushOpacity(0.22))
        {
            const double tile = 160;
            for (var r = 0; r < 6; r++)
            {
                for (var c = 0; c < 10; c++)
                {
                    var variant = ((c * 73856093) ^ (r * 19349663)) >> 4 & 3;
                    ctx.DrawImage(_assets.Floor(level, variant), new Rect(c * tile - 0.5, r * tile - 0.5, tile + 1, tile + 1));
                }
            }
        }

        ctx.FillRectangle(Ui.Brush("#B3060A14"), bounds);
        DrawSoftBlob(ctx, 240, 160, 480, 340, "#FFD447", 42);
        DrawSoftBlob(ctx, 1380, 760, 520, 360, "#38BDF8", 36);
        DrawSparkles(ctx, time, BackdropSparkles, 1.0);

        // zlati konfeti
        for (var i = 0; i < 12; i++)
        {
            var fx = (i * 137.5 + 60) % DesignWidth;
            var fy = ((time * (36 + i * 4) + i * 71) % (DesignHeight + 40)) - 20;
            var color = SparklePalette[i % SparklePalette.Length];
            ctx.DrawRectangle(
                Ui.Brush(color),
                null,
                new Rect(fx + Math.Sin(time * 2 + i) * 18, fy, 7, 12),
                0,
                0);
        }
    }

    // ---------------------------------------------------------------------
    // Končni zaključek
    // ---------------------------------------------------------------------

    private void DrawFinalEnding(DrawingContext ctx, double time, string? hoveredKey, Action<HitRegion> register)
    {
        var bounds = new Rect(0, 0, DesignWidth, DesignHeight);
        ctx.FillRectangle(Ui.LinearV("#1B1206", "#070B16"), bounds);
        DrawSoftBlob(ctx, DesignWidth / 2, 260 + Math.Sin(time * 0.5) * 16, 720, 360, "#F5B700", 44);
        DrawSoftBlob(ctx, 260, 760, 480, 300, "#7C3AED", 36);
        DrawSoftBlob(ctx, 1360, 720, 480, 300, "#38BDF8", 30);
        DrawSparkles(ctx, time, BackdropSparkles, 1.1);

        DrawCrown(ctx, DesignWidth / 2, 78, 96, Ui.Gold, 1.0);
        Ui.Sparkle(ctx, DesignWidth / 2 - 82, 66, 11, Ui.GoldLight, 0.9);
        Ui.Sparkle(ctx, DesignWidth / 2 + 82, 66, 11, Ui.GoldLight, 0.9);

        Ui.Text(
            ctx,
            "ČESTITKE!",
            DesignWidth / 2,
            108,
            92,
            Ui.Gold,
            Ui.ExtraBold,
            TextAlign.Center,
            brush: Ui.LinearV("#FFF5C2", "#F5B700"),
            shadow: "#000000B0");
        Ui.Text(ctx, "Carska kača je osvojila kraljestvo", DesignWidth / 2, 224, 29, Ui.Ink, Ui.SemiBold, TextAlign.Center);

        var card = new Rect(470, 286, 660, 388);
        Ui.RoundRect(ctx, new Rect(card.X, card.Y + 8, card.Width, card.Height), 28, Ui.Brush("#66000000"));
        Ui.RoundRect(ctx, card, 28, Ui.LinearV("#1E2C48F5", "#0B1322FA"), Ui.Brush(Ui.Gold), 2);
        Ui.RoundRect(ctx, card.Deflate(7), 22, null, Ui.Brush("#FFD44744"), 1.2);

        var imperial = SkinCatalog.GetById("skin-carska");
        var panel = new Rect(card.X + 22, card.Y + 22, card.Width - 44, card.Height - 44);
        DrawSkinHero(ctx, panel, imperial, time, 0.5, locked: false);

        Ui.Text(
            ctx,
            "Vseh 9 stopenj je dokončanih in vsi skini so odklenjeni.",
            DesignWidth / 2,
            706,
            19,
            Ui.InkSoft,
            Ui.Medium,
            TextAlign.Center);
        Ui.Text(
            ctx,
            "Tvoja kača zdaj nosi krono Kraljevske poti. Hvala za igro!",
            DesignWidth / 2,
            742,
            15,
            Ui.Muted,
            Ui.Regular,
            TextAlign.Center);

        var menuButton = new Rect(DesignWidth / 2 - 160, 792, 320, 54);
        DrawButton(ctx, menuButton, "V glavni meni  (Esc)", true, false, hoveredKey == "btn:menu");
        register(new HitRegion("btn:menu", menuButton, GameCommand.Back));

        DrawCenteredHints(ctx, 860, ("Esc / Enter", "nazaj v glavni meni"), ("F11", "celoten zaslon"));
    }

    // ---------------------------------------------------------------------
    // Pomožne risarske funkcije
    // ---------------------------------------------------------------------

    private static void DrawBitmapCentered(DrawingContext ctx, Bitmap bitmap, Rect rect)
    {
        var size = Math.Min(rect.Width, rect.Height);
        var x = rect.X + (rect.Width - size) / 2;
        var y = rect.Y + (rect.Height - size) / 2;
        ctx.DrawImage(bitmap, new Rect(0, 0, bitmap.PixelSize.Width, bitmap.PixelSize.Height), new Rect(x, y, size, size));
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
}
