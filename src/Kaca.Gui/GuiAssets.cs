using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Kaca.Core.Skins;

namespace Kaca.Gui;

/// <summary>Naložene generirane slike in pisava. Vsebina je vgrajena v sestav.</summary>
public sealed class GuiAssets
{
    private static readonly string[] Themes =
    [
        "travnik", "sadovnjak", "most", "vrtinci", "noc",
        "led", "rudnik", "labirint", "prestol",
    ];

    private readonly Dictionary<string, Bitmap> _bitmaps = new(StringComparer.Ordinal);

    public static GuiAssets Instance { get; } = new();

    public FontFamily FontFamily { get; } = new("avares://Kaca.Gui/Assets/Fonts#Noto Sans");

    public Bitmap IconBitmap { get; }

    private GuiAssets()
    {
        foreach (var skin in SkinCatalog.All)
        {
            LoadSkin(skin.Id);
        }

        LoadSkin("dragon");

        for (var themeIndex = 0; themeIndex < Themes.Length; themeIndex++)
        {
            for (var variant = 0; variant < 4; variant++)
            {
                Add($"floor:{themeIndex}:{variant}", $"floors/{Themes[themeIndex]}_{variant}.png");
            }
        }

        Add("apple", "objects/apple.png");
        for (var rock = 0; rock < 3; rock++)
        {
            Add($"rock:{rock}", $"objects/rock_{rock}.png");
        }

        Add("ice", "objects/ice.png");
        Add("portal:a", "objects/portal_a.png");
        Add("portal:b", "objects/portal_b.png");
        Add("portal:c", "objects/portal_c.png");
        Add("vent:calm", "objects/vent_calm.png");
        Add("vent:warning", "objects/vent_warning.png");
        Add("vent:eruption", "objects/vent_eruption.png");
        Add("guard", "objects/guard.png");
        Add("fog:0", "objects/fog_0.png");
        Add("fog:1", "objects/fog_1.png");
        Add("icon", "icon.png");
        IconBitmap = _bitmaps["icon"];
    }

    private void LoadSkin(string id)
    {
        Add($"snake:{id}:head", $"snakes/{id}/head.png");
        Add($"snake:{id}:body", $"snakes/{id}/body.png");
        Add($"snake:{id}:corner", $"snakes/{id}/corner.png");
        Add($"snake:{id}:tail", $"snakes/{id}/tail.png");
    }

    private void Add(string key, string relativePath)
    {
        var uri = new Uri($"avares://Kaca.Gui/Assets/{relativePath}");
        using var stream = AssetLoader.Open(uri);
        _bitmaps[key] = new Bitmap(stream);
    }

    public Bitmap Snake(string spriteId, string part)
    {
        return _bitmaps[$"snake:{spriteId}:{part}"];
    }

    public Bitmap Floor(int levelNumber, int variant)
    {
        var theme = Math.Clamp(levelNumber, 1, 9) - 1;
        return _bitmaps[$"floor:{theme}:{variant & 3}"];
    }

    public Bitmap Get(string key) => _bitmaps[key];

    public static int ThemeIndexForLevel(int levelNumber) => Math.Clamp(levelNumber, 1, 9) - 1;

    public static string ThemeName(int levelNumber) => Themes[Math.Clamp(levelNumber, 1, 9) - 1];

    public static string SpriteIdForSkin(SkinDefinition skin)
    {
        return string.Equals(skin.Id, "dragon", StringComparison.Ordinal) ? "dragon" : skin.Id;
    }
}
