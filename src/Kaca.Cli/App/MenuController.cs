using System.Text;
using Kaca.Cli.Rendering;
using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Progression;
using Kaca.Core.Skins;

namespace Kaca.Cli.App;

/// <summary>Zasloni, ki jih upravlja <see cref="MenuController"/>.</summary>
public enum MenuScreenKind
{
    MainMenu = 0,
    LevelSelect = 1,
    SkinSelect = 2,
    HowToPlay = 3,
    ConfirmReset = 4,
    LevelComplete = 5,
    FinalEnding = 6,
}

/// <summary>Dejanje, ki ga po obdelavi tipke izvede <see cref="AppHost"/>.</summary>
public enum MenuAction
{
    None = 0,
    Quit = 1,
    StartLevel = 2,
}

/// <summary>Rezultat obdelave ene tipke v meniju.</summary>
public sealed record MenuHandleResult(
    MenuAction Action,
    int? LevelNumber = null,
    bool ProfileChanged = false);

/// <summary>
/// Čist upravljalnik stanj menijev, izbire stopenj in skinov, potrditve ponastavitve
/// ter zaključnih zaslonov. Ne bere terminala in ne shranjuje sam.
/// </summary>
public sealed class MenuController
{
    public const string CorruptProfileNotice = "Prejšnji napredek je bil poškodovan; ustvarjen je nov profil.";

    private static readonly string[] MainMenuLabels =
    [
        "Igraj",
        "Stopnje",
        "Skini",
        "Kako igrati",
        "Ponastavi napredek",
        "Izhod",
    ];

    private readonly bool _ascii;
    private readonly TimeProvider _timeProvider;
    private PlayerProfile _profile;
    private MenuScreenKind _kind = MenuScreenKind.MainMenu;
    private int _mainIndex;
    private int _levelIndex;
    private int _skinIndex;
    private string? _notice;
    private bool _corruptionRecovered;
    private string? _corruptionBackupName;
    private CompletionInfo? _completion;

    public MenuController(PlayerProfile profile, bool asciiMode = false, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(profile);
        _profile = profile;
        _ascii = asciiMode;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _skinIndex = Math.Max(0, IndexOfSkin(profile.SelectedSkinId));
    }

    private sealed record CompletionInfo(int Level, int Score, ProgressionResult Result, string? Warning);

    public PlayerProfile Profile => _profile;

    public MenuScreenKind Kind => _kind;

    public bool AsciiMode => _ascii;

    public string? Notice => _notice;

    /// <summary>Indeks izbrane vrstice v glavnem meniju (samo za branje; uporablja ga grafični vmesnik).</summary>
    public int MainMenuIndex => _mainIndex;

    /// <summary>Indeks izbranega polja v mreži stopenj (0–8).</summary>
    public int LevelIndex => _levelIndex;

    /// <summary>Indeks izbranega skina v katalogu (0–9).</summary>
    public int SkinIndex => _skinIndex;

    public int? CompletionLevel => _completion?.Level;

    public int CompletionScore => _completion?.Score ?? 0;

    public int? CompletionPreviousBest => _completion?.Result.PreviousBestScore;

    public bool CompletionFirst => _completion?.Result.FirstCompletion ?? false;

    public bool CompletionNewBest => _completion?.Result.NewBestScore ?? false;

    public IReadOnlyList<int> CompletionUnlockedLevels =>
        _completion is null ? Array.Empty<int>() : _completion.Result.NewlyUnlockedLevels;

    public IReadOnlyList<string> CompletionUnlockedSkins =>
        _completion is null ? Array.Empty<string>() : _completion.Result.NewlyUnlockedSkins;

    public string? CompletionWarning => _completion?.Warning;

    public bool CorruptionRecovered => _corruptionRecovered;

    public string? CorruptionBackupName => _corruptionBackupName;

    public TextScreen Screen => BuildScreen();

    public void ApplyProfile(PlayerProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        _profile = profile;
    }

    public void SetNotice(string? notice)
    {
        _notice = notice;
    }

    public void SetCorruptionNotice(string? backupPath)
    {
        _corruptionRecovered = true;
        _corruptionBackupName = string.IsNullOrWhiteSpace(backupPath)
            ? null
            : Path.GetFileName(backupPath);
    }

    public void ShowMainMenu()
    {
        _kind = MenuScreenKind.MainMenu;
        _completion = null;
        _notice = null;
    }

    /// <summary>Nastavi izbrano vrstico glavnega menija (uporablja grafični vmesnik ob lebdenju miške).</summary>
    public void SelectMainMenu(int index)
    {
        if (_kind != MenuScreenKind.MainMenu || index < 0 || index >= MainMenuLabels.Length || _mainIndex == index)
        {
            return;
        }

        _mainIndex = index;
        _notice = null;
    }

    /// <summary>Nastavi izbrano polje v mreži stopenj (0–8).</summary>
    public void SelectLevel(int index)
    {
        if (_kind != MenuScreenKind.LevelSelect || index < 0 || index >= LevelCatalog.Count || _levelIndex == index)
        {
            return;
        }

        _levelIndex = index;
        _notice = null;
    }

    /// <summary>Nastavi izbrani skin v katalogu (0–9).</summary>
    public void SelectSkin(int index)
    {
        if (_kind != MenuScreenKind.SkinSelect || index < 0 || index >= SkinCatalog.All.Length || _skinIndex == index)
        {
            return;
        }

        _skinIndex = index;
        _notice = null;
    }

    public void ShowLevelCompletion(
        int level,
        int score,
        ProgressionResult result,
        string? saveWarning = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        _profile = result.Profile;
        _completion = new CompletionInfo(level, score, result, saveWarning);
        _notice = null;
        _kind = level == LevelCatalog.Count && result.FirstCompletion
            ? MenuScreenKind.FinalEnding
            : MenuScreenKind.LevelComplete;
    }

    public MenuHandleResult Handle(GameCommand command)
    {
        if (command == GameCommand.Quit)
        {
            return new MenuHandleResult(MenuAction.Quit);
        }

        return _kind switch
        {
            MenuScreenKind.MainMenu => HandleMainMenu(command),
            MenuScreenKind.LevelSelect => HandleLevelSelect(command),
            MenuScreenKind.SkinSelect => HandleSkinSelect(command),
            MenuScreenKind.HowToPlay => HandleHowToPlay(command),
            MenuScreenKind.ConfirmReset => HandleConfirmReset(command),
            MenuScreenKind.LevelComplete => HandleLevelComplete(command),
            MenuScreenKind.FinalEnding => HandleFinalEnding(command),
            _ => new MenuHandleResult(MenuAction.None),
        };
    }

    private MenuHandleResult HandleMainMenu(GameCommand command)
    {
        switch (command)
        {
            case GameCommand.Up:
                _notice = null;
                _mainIndex = (_mainIndex + MainMenuLabels.Length - 1) % MainMenuLabels.Length;
                return new MenuHandleResult(MenuAction.None);
            case GameCommand.Down:
                _notice = null;
                _mainIndex = (_mainIndex + 1) % MainMenuLabels.Length;
                return new MenuHandleResult(MenuAction.None);
            case GameCommand.Confirm:
                _notice = null;
                return ActivateMainMenu();
            case GameCommand.Back:
                return new MenuHandleResult(MenuAction.Quit);
            default:
                return new MenuHandleResult(MenuAction.None);
        }
    }

    private MenuHandleResult ActivateMainMenu()
    {
        switch (_mainIndex)
        {
            case 0:
                return new MenuHandleResult(MenuAction.StartLevel, NextPlayableLevel());
            case 1:
                _kind = MenuScreenKind.LevelSelect;
                _levelIndex = Math.Clamp(NextPlayableLevel() - 1, 0, LevelCatalog.Count - 1);
                return new MenuHandleResult(MenuAction.None);
            case 2:
                _kind = MenuScreenKind.SkinSelect;
                _skinIndex = Math.Max(0, IndexOfSkin(_profile.SelectedSkinId));
                return new MenuHandleResult(MenuAction.None);
            case 3:
                _kind = MenuScreenKind.HowToPlay;
                return new MenuHandleResult(MenuAction.None);
            case 4:
                _kind = MenuScreenKind.ConfirmReset;
                return new MenuHandleResult(MenuAction.None);
            default:
                return new MenuHandleResult(MenuAction.Quit);
        }
    }

    private MenuHandleResult HandleLevelSelect(GameCommand command)
    {
        switch (command)
        {
            case GameCommand.Up:
                _notice = null;
                if (_levelIndex >= 3)
                {
                    _levelIndex -= 3;
                }

                return new MenuHandleResult(MenuAction.None);
            case GameCommand.Down:
                _notice = null;
                if (_levelIndex <= 5)
                {
                    _levelIndex += 3;
                }

                return new MenuHandleResult(MenuAction.None);
            case GameCommand.Left:
                _notice = null;
                if (_levelIndex % 3 > 0)
                {
                    _levelIndex--;
                }

                return new MenuHandleResult(MenuAction.None);
            case GameCommand.Right:
                _notice = null;
                if (_levelIndex % 3 < 2)
                {
                    _levelIndex++;
                }

                return new MenuHandleResult(MenuAction.None);
            case GameCommand.Confirm:
                var level = _levelIndex + 1;
                if (_profile.UnlockedLevels.Contains(level))
                {
                    _notice = null;
                    return new MenuHandleResult(MenuAction.StartLevel, level);
                }

                _notice = $"Dokonči stopnjo {level - 1}";
                return new MenuHandleResult(MenuAction.None);
            case GameCommand.Back:
                _notice = null;
                _kind = MenuScreenKind.MainMenu;
                return new MenuHandleResult(MenuAction.None);
            default:
                return new MenuHandleResult(MenuAction.None);
        }
    }

    private MenuHandleResult HandleSkinSelect(GameCommand command)
    {
        switch (command)
        {
            case GameCommand.Up:
                _notice = null;
                if (_skinIndex > 0)
                {
                    _skinIndex--;
                }

                return new MenuHandleResult(MenuAction.None);
            case GameCommand.Down:
                _notice = null;
                if (_skinIndex < SkinCatalog.All.Length - 1)
                {
                    _skinIndex++;
                }

                return new MenuHandleResult(MenuAction.None);
            case GameCommand.Confirm:
                var skin = SkinCatalog.All[_skinIndex];
                if (!_profile.UnlockedSkins.Contains(skin.Id))
                {
                    _notice = $"Skin {skin.Name} je zaklenjen. Odkleni z dokončanjem stopnje {skin.UnlockLevel ?? 0}.";
                    return new MenuHandleResult(MenuAction.None);
                }

                var previousSkin = _profile.SelectedSkinId;
                var selectResult = ProgressionService.SelectSkin(_profile, skin.Id, _timeProvider);
                if (!selectResult.IsSuccess)
                {
                    _notice = selectResult.Message;
                    return new MenuHandleResult(MenuAction.None);
                }

                _profile = selectResult.Profile;
                _kind = MenuScreenKind.MainMenu;
                _notice = selectResult.Message;
                var changed = !string.Equals(previousSkin, _profile.SelectedSkinId, StringComparison.Ordinal);
                return new MenuHandleResult(MenuAction.None, ProfileChanged: changed);
            case GameCommand.Back:
                _notice = null;
                _kind = MenuScreenKind.MainMenu;
                return new MenuHandleResult(MenuAction.None);
            default:
                return new MenuHandleResult(MenuAction.None);
        }
    }

    private MenuHandleResult HandleHowToPlay(GameCommand command)
    {
        if (command is GameCommand.Back or GameCommand.Confirm)
        {
            _notice = null;
            _kind = MenuScreenKind.MainMenu;
        }

        return new MenuHandleResult(MenuAction.None);
    }

    private MenuHandleResult HandleConfirmReset(GameCommand command)
    {
        switch (command)
        {
            case GameCommand.Confirm:
                _profile = ProgressionService.Reset(_profile, _timeProvider);
                _kind = MenuScreenKind.MainMenu;
                _mainIndex = 0;
                _notice = "Napredek je ponastavljen.";
                return new MenuHandleResult(MenuAction.None, ProfileChanged: true);
            case GameCommand.Back:
                _kind = MenuScreenKind.MainMenu;
                _notice = null;
                return new MenuHandleResult(MenuAction.None);
            default:
                return new MenuHandleResult(MenuAction.None);
        }
    }

    private MenuHandleResult HandleLevelComplete(GameCommand command)
    {
        switch (command)
        {
            case GameCommand.Confirm:
                if (_completion is { Level: < LevelCatalog.Count } completion)
                {
                    return new MenuHandleResult(MenuAction.StartLevel, completion.Level + 1);
                }

                return new MenuHandleResult(MenuAction.None);
            case GameCommand.Restart:
                if (_completion is { } current)
                {
                    return new MenuHandleResult(MenuAction.StartLevel, current.Level);
                }

                return new MenuHandleResult(MenuAction.None);
            case GameCommand.Back:
                _kind = MenuScreenKind.MainMenu;
                _completion = null;
                _notice = null;
                _mainIndex = 0;
                return new MenuHandleResult(MenuAction.None);
            default:
                return new MenuHandleResult(MenuAction.None);
        }
    }

    private MenuHandleResult HandleFinalEnding(GameCommand command)
    {
        if (command == GameCommand.Back)
        {
            _kind = MenuScreenKind.MainMenu;
            _completion = null;
            _notice = null;
            _mainIndex = 0;
        }

        return new MenuHandleResult(MenuAction.None);
    }

    private int NextPlayableLevel()
    {
        var lastUnlocked = PlayerProfile.FirstLevel;
        for (var level = PlayerProfile.FirstLevel; level <= LevelCatalog.Count; level++)
        {
            if (!_profile.UnlockedLevels.Contains(level))
            {
                continue;
            }

            lastUnlocked = level;
            if (!_profile.CompletedLevels.Contains(level))
            {
                return level;
            }
        }

        return lastUnlocked;
    }

    private static int IndexOfSkin(string skinId)
    {
        for (var index = 0; index < SkinCatalog.All.Length; index++)
        {
            if (string.Equals(SkinCatalog.All[index].Id, skinId, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return 0;
    }

    /// <summary>Šest-celičen predogled kače v skladu z ASCII/Unicode načinom.</summary>
    public static string PreviewSnake(SkinDefinition skin, bool ascii)
    {
        ArgumentNullException.ThrowIfNull(skin);
        if (ascii)
        {
            return SkinCatalog.AsciiHead + string.Concat(Enumerable.Repeat(SkinCatalog.AsciiBody, 5));
        }

        return skin.HeadGlyph + string.Concat(Enumerable.Repeat(skin.BodyGlyph, 5));
    }

    private TextScreen BuildScreen()
    {
        return _kind switch
        {
            MenuScreenKind.MainMenu => BuildMainMenu(),
            MenuScreenKind.LevelSelect => BuildLevelSelect(),
            MenuScreenKind.SkinSelect => BuildSkinSelect(),
            MenuScreenKind.HowToPlay => BuildHowToPlay(),
            MenuScreenKind.ConfirmReset => BuildConfirmReset(),
            MenuScreenKind.LevelComplete => BuildLevelComplete(),
            MenuScreenKind.FinalEnding => BuildFinalEnding(),
            _ => BuildMainMenu(),
        };
    }

    private TextScreen BuildMainMenu()
    {
        var lines = new List<string>(MainMenuLabels.Length);
        for (var index = 0; index < MainMenuLabels.Length; index++)
        {
            var marker = index == _mainIndex ? ">" : " ";
            lines.Add($"{marker} {MainMenuLabels[index]}");
        }

        var footer = new List<string>
        {
            "Puščice/WASD: izbira   Enter: potrditev   Esc: izhod",
        };
        if (!string.IsNullOrWhiteSpace(_notice))
        {
            footer.Add(_notice);
        }

        if (_corruptionRecovered)
        {
            footer.Add(CorruptProfileNotice);
            if (!string.IsNullOrWhiteSpace(_corruptionBackupName))
            {
                footer.Add($"Varnostna kopija: {_corruptionBackupName}");
            }
        }

        return ScreenOf("Kača: Kraljevska pot", lines, footer);
    }

    private TextScreen BuildLevelSelect()
    {
        const int cellWidth = 20;
        var lines = new List<string>(9);
        for (var row = 0; row < 3; row++)
        {
            var cells = new List<string[]>(3);
            for (var column = 0; column < 3; column++)
            {
                var index = row * 3 + column;
                var level = index + 1;
                var definition = LevelCatalog.Get(level);
                var selected = index == _levelIndex;
                var completed = _profile.CompletedLevels.Contains(level);
                var locked = !_profile.UnlockedLevels.Contains(level);
                var status = completed
                    ? (_ascii ? "v" : "✓")
                    : locked
                        ? (_ascii ? "x" : "Z")
                        : " ";
                var marker = selected ? ">" : " ";
                var best = _profile.BestScores.TryGetValue(level, out var value) ? value : (int?)null;
                var detail = completed
                    ? $"Najbolje: {best ?? 0}"
                    : locked
                        ? $"Dokonči stopnjo {level - 1}"
                        : "Odklenjeno";

                cells.Add(
                [
                    $"{marker} [{status}] {level}. stopnja",
                    $"  {definition.Name}",
                    $"  {detail}",
                ]);
            }

            for (var cellLine = 0; cellLine < 3; cellLine++)
            {
                lines.Add(string.Join(
                    " ",
                    cells.Select(cell => FitCell(cell[cellLine], cellWidth))));
            }
        }

        var footer = new List<string>
        {
            "Puščice/WASD: izbira   Enter: začni   Esc: nazaj",
        };
        if (!string.IsNullOrWhiteSpace(_notice))
        {
            footer.Add(_notice);
        }

        return ScreenOf("Stopnje", lines, footer);
    }

    private TextScreen BuildSkinSelect()
    {
        var lines = new List<string>(SkinCatalog.All.Length);
        foreach (var skin in SkinCatalog.All)
        {
            var active = string.Equals(_profile.SelectedSkinId, skin.Id, StringComparison.Ordinal);
            var locked = !_profile.UnlockedSkins.Contains(skin.Id);
            var marker = _skinIndex == skin.Tier ? ">" : " ";
            var status = active
                ? (_ascii ? "v" : "✓")
                : locked
                    ? (_ascii ? "x" : "⚿")
                    : " ";
            var preview = PreviewSnake(skin, _ascii);
            var line = $"{marker} {status} {skin.Tier}. {skin.Name.PadRight(11)} {preview}";
            if (locked)
            {
                line += $"  Odkleni z dokončanjem stopnje {skin.UnlockLevel ?? 0}";
            }

            lines.Add(line);
        }

        var footer = new List<string>
        {
            "Puščice/WASD: izbira   Enter: izberi   Esc: nazaj",
        };
        if (!string.IsNullOrWhiteSpace(_notice))
        {
            footer.Add(_notice);
        }

        return ScreenOf("Skini", lines, footer);
    }

    private TextScreen BuildHowToPlay()
    {
        var lines = new List<string>
        {
            "Premikanje: puščice ali W/A/S/D.",
            "Pavza: P   Ponovni zagon po koncu ali pavzi: R   Meni: Esc.",
            "Vsako jabolko doda 10 × številka stopnje točk, zmaga pa bonus 50 × N.",
            "Cilj: pojej vsa jabolka, preden trčiš v rob, skalo, telo ali nevarnost.",
            "Posebnosti: portali, megla, led, ognjene odprtine, stražarja in Zmaj.",
            "Skini so samo kozmetični in se odklenejo z dokončanjem stopenj.",
            string.Empty,
            "Enter ali Esc: nazaj v glavni meni",
        };
        return ScreenOf("Kako igrati", lines, null);
    }

    private TextScreen BuildConfirmReset()
    {
        var lines = new List<string>
        {
            "Ali res želiš ponastaviti ves napredek?",
            "Dokončane stopnje, najboljši rezultati in odklenjeni skini bodo izgubljeni.",
            string.Empty,
            "Enter: potrdi ponastavitev",
            "Esc: prekliči",
        };
        return ScreenOf("Ponastavi napredek", lines, null);
    }

    private TextScreen BuildLevelComplete()
    {
        var completion = _completion!;
        var lines = new List<string>
        {
            $"Stopnja {completion.Level}: {LevelCatalog.Get(completion.Level).Name}",
            $"Rezultat: {completion.Score}",
            completion.Result.NewBestScore
                ? $"Novi najboljši rezultat: {completion.Score}"
                : $"Najboljši rezultat: {completion.Result.Profile.BestScores[completion.Level]}",
        };

        if (!completion.Result.NewlyUnlockedSkins.IsDefaultOrEmpty)
        {
            var skin = SkinCatalog.GetById(completion.Result.NewlyUnlockedSkins[0]);
            lines.Add($"Odklenjeno: {skin.Name}");
            lines.Add($"Predogled: {PreviewSnake(skin, _ascii)}");
        }

        if (!completion.Result.NewlyUnlockedLevels.IsDefaultOrEmpty)
        {
            var nextLevel = completion.Result.NewlyUnlockedLevels[0];
            lines.Add($"Odklenjena stopnja: {nextLevel} - {LevelCatalog.Get(nextLevel).Name}");
        }

        lines.Add(string.Empty);
        lines.Add(completion.Level < LevelCatalog.Count
            ? "Naprej: Enter   Ponovni zagon: R   Glavni meni: Esc"
            : "Ponovni zagon: R   Glavni meni: Esc");

        var footer = completion.Warning is null
            ? null
            : new[] { $"Opozorilo: napredka ni bilo mogoče shraniti ({completion.Warning})" };

        return ScreenOf($"Stopnja {completion.Level} dokončana", lines, footer);
    }

    private TextScreen BuildFinalEnding()
    {
        var skin = SkinCatalog.GetById("skin-carska");
        var lines = new List<string>
        {
            "Vse 9 stopenj je dokončanih in vsi skini so odklenjeni.",
            $"Predogled: {PreviewSnake(skin, _ascii)}",
            string.Empty,
            "Pritisni Esc za vrnitev v glavni meni.",
        };
        return ScreenOf("Čestitke, Carska kača!", lines, null);
    }

    private TextScreen ScreenOf(string title, IEnumerable<string> lines, IEnumerable<string>? footer)
    {
        var localizedLines = lines.Select(ToDisplay).ToList();
        var footerText = footer is null
            ? null
            : string.Join(Environment.NewLine, footer.Where(line => line is not null).Select(ToDisplay));
        return new TextScreen(ToDisplay(title), localizedLines, footerText);
    }

    private string ToDisplay(string text) => _ascii ? ToAscii(text) : text;

    private static string ToAscii(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            builder.Append(character switch
            {
                'č' => 'c',
                'Č' => 'C',
                'ć' => 'c',
                'Ć' => 'C',
                'š' => 's',
                'Š' => 'S',
                'ž' => 'z',
                'Ž' => 'Z',
                'đ' => 'd',
                'Đ' => 'D',
                '×' => 'x',
                '✓' => 'v',
                '⚿' => 'x',
                '—' => '-',
                '·' => '.',
                _ => character < 128 ? character : '?',
            });
        }

        return builder.ToString();
    }

    private static string FitCell(string text, int width)
    {
        if (text.Length == width)
        {
            return text;
        }

        if (text.Length > width)
        {
            return text[..width];
        }

        return text.PadRight(width);
    }
}
