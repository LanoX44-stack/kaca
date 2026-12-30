using Avalonia;
using Kaca.Cli.App;

namespace Kaca.Gui;

/// <summary>Vrsta območja, ki ob lebdenju miške spremeni izbiro v meniju.</summary>
public enum HoverKind
{
    None = 0,
    MainMenu = 1,
    Level = 2,
    Skin = 3,
}

/// <summary>Klikabilno območje na zaslonu (v koordinatah načrta 1600 × 900).</summary>
public sealed record HitRegion(
    string Key,
    Rect Rect,
    GameCommand Command,
    HoverKind HoverKind = HoverKind.None,
    int HoverIndex = -1);
