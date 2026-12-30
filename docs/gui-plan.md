# Načrt grafične različice (Kaca.Gui)

> Ta načrt nadgrajuje prvotno OpenSpec specifikacijo (terminalna igra). Jedro pravil
> (`Kaca.Core`) in terminalska različica (`Kaca.Cli`) ostaneta nespremenjena in še naprej
> testirana; grafična različica je nova, samostojna namizna aplikacija.

## Cilj

- Samostojna grafična aplikacija za namizje (brez terminalskega okna).
- Zagon v celozaslonskem načinu (F11 preklaplja celoten zaslon / okno).
- Realistične podobe kače in okolja namesto znakovnih glifov.
- Vseh 9 stopenj, 10 skinov, napredek, shramba in meniji ostanejo enaki kot v CLI različici.

## Tehnologija

| Sestavina | Izbira | Zakaj |
|-----------|--------|-------|
| Jezik | C# 14 / .NET 10 | nadaljevanje obstoječe rešitve |
| Grafično ogrodje | Avalonia UI 11.3.x (`Avalonia`, `Avalonia.Desktop`) | čist .NET, cross-platform (Linux/Windows/macOS), Skia izris, celozaslonska okna, tipkovnica in miška, brez ročnega P/Invoke |
| Izris igre | lasten `Control` z `DrawingContext` (brez XAML/MVVM) | popoln nadzor nad izrisom, enaka logika kot `RenderBuffer`, ni odvisnosti od tem |
| Pravila igre | obstoječi `Kaca.Core` (`GameEngine`, `LevelCatalog`, `ProgressionService`, `JsonProgressStore`) | deterministično jedro se ne podvaja |
| Meniji | obstoječi `MenuController` iz `Kaca.Cli` (dodane le read-only lastnosti za indekse) | enako vedenje menijev in odklepanja kot v CLI |
| Shramba | isti `profile.json` (`ProfilePaths`) | napredek je skupen obema različicama |

Nova struktura:

```text
src/Kaca.Core/            (nespremenjeno jedro)
src/Kaca.Cli/             (obstoječa terminalska različica)
src/Kaca.Gui/             (nova grafična aplikacija)
  Program.cs, App.cs, GameWindow.cs
  GameSurface.cs          (izris + vnos)
  GameSession.cs          (časovni korak 60 FPS, tick po SpeedHz)
  SnakePainter.cs         (kača, zmaj, predogledi)
  GameSceneRenderer.cs    (plošča, predmeti, megla, HUD, prekrivni zasloni)
  MenuSceneRenderer.cs    (glavni meni, stopnje, skini, navodila, zaključki)
  GuiAssets.cs, Ui.cs, HitRegion.cs
  Assets/                 (generirane slike + pisave Noto Sans)
tools/generate_assets.py  (izvirni generator slik; rezultat je commitan v Assets/)
```

## Grafika – od kod

Vse slike so **izvirne in generirane lokalno** s skriptom `tools/generate_assets.py`
(Python + Pillow, samo razvojno orodje). V repozitorij se shranijo končni PNG-ji, zato
za zagon ali build Python ni potreben. Ni prenesenih tujih slik, licenčnih ali avtorskih
vprašanj; vsak skin dobi svojo paleto in vzorec iz `SkinCatalog`.

Generirani sklopi:

- **Kača (10 skinov)**: glava z očmi, nosnicami in luskami, telo (ravno + ovinek), rep;
  posebnosti: zlata krona (Kraljevska), hermelin ovratnik (Cesarska), mavrični vzorec (Carska).
- **Okolje**: 9 tem tal (travnik, sadovnjak, kamniti most, vrtinci, nočni gozd, led,
  rudnik, labirint, prestol) po 4 različice; skala (3 različice), ledeni blok, jabolko,
  portali (3 barve), ognjene odprtine (mirno/opozorilo/izbruh), stražar, megla.
- **Zmaj**: glava z rogovi, telo z hrbtenicami, rep (stopnja 9).
- **Ikona** aplikacije.

Učinki skinov (lesk, bleščanje, utripanje, iskre, avrora) se dodajo dinamično
v `SnakePainter` iz palete skina.

## Izris in igranje

- Okno je privzeto celozaslonsko; ohrani razmerje plošče in jo sredinsko poravna.
- 60 FPS osveževanje; `GameEngine.Step` se kliče s frekvenco `SpeedHz` stopnje,
  vnos smeri gre v čakalno vrsto (največ 2), enako kot v CLI.
- Tipke: puščice/WASD, Enter/Space potrdi, Esc nazaj/izhod, P pavza, R ponovni zagon,
  Q izhod, F11 celoten zaslon. Meniji podpirajo tudi miško (hover + klik).
- Prekrivni zasloni: pavza, konec igre (vzrok smrti), zaključek stopnje z odklenjenim
  skinom, končni zaključek po stopnji 9.
- Ob zaključku stopnje: `ProgressionService.ApplyLevelCompleted` → `JsonProgressStore.SaveAsync`
  (atomsko) → zaslon z rezultatom; napaka shranjevanja je le opozorilo.

## Koraki izvedbe

1. Projekt `Kaca.Gui` z Avalonia 11.3.x, celozaslonsko okno, vključen v `Kaca.sln`.
2. Generator slik + prvi niz grafik (kača, okolje, zmaj, ikona) in vizualni pregled.
3. `GameSurface` + `GameSceneRenderer`: plošča, kača, predmeti, megla, HUD.
4. Meniji in vsi zasloni (glavni, stopnje, skini, navodila, potrditev ponastavitve,
   zaključek stopnje, končni zaključek) s tipkovnico in miško.
5. Povezava z igralno zanko, napredkom in shrambo; testi obstoječe rešitve ostanejo zeleni.
6. Objava: samostojni publish, bližnjica na namizju brez terminalskega okna,
   posodobljen README, CI build na vseh treh sistemih.

## Stanje

- Vseh 6 korakov je izvedenih; rešitev se zgradi brez opozoril in vseh 260 testov
  (vključno z novimi testi `GameSession` in `GameController` v `Kaca.Tests/Gui`) je zelenih.
- Grafična različica je vizualno pregledana prek vseh demo zaslonov (glavni meni, stopnje,
  skini, navodila, potrditev ponastavitve, igralne stopnje 1–9, zaključek stopnje, končni
  zaključek) ter preizkušena s tipkovnico in miško.
- Objava: `dotnet publish src/Kaca.Gui/Kaca.Gui.csproj -c Release -o "$HOME/.local/share/kaca-gui"`,
  zaganjalnik `~/.local/bin/kaca` in namizni bližnjici brez terminalskega okna.
- Ročni playtest je izveden 2026-12-30 (dejanski metod: avtomatizirani tester/bot z 30
  semen na stopnjo + GUI preizkus); kontrolni seznam v
  [`docs/playtest-checklist.md`](playtest-checklist.md).
