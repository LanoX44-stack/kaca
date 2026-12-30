# Kača: Kraljevska pot

**Status:** implementirano (`implemented`). Eden vir resnice je [`openspec/kaca.oschema.json`](openspec/kaca.oschema.json). Implementacija je razdeljena na proste projekte `Kaca.Core` (pravila, brez UI), `Kaca.Cli` (terminal), `Kaca.Gui` (grafična namizna različica, Avalonia UI) in `Kaca.Tests` (xUnit).

Cilj je klasična kača z **9 stopnjami od lažjega do težjega** in **10 skini**, od katerih **9 odklenite z dokončanjem stopenj** – od preproste Zelene do carske avrora-kače.

## Hitri zagon

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet run --project src/Kaca.Cli -c Release
```

## Grafična različica (Kaca.Gui)

Samostojna namizna aplikacija (Avalonia UI 11.3, .NET 10) brez terminalskega okna.
Privzeto se odpre čez celoten zaslon (`F11` preklopi celoten zaslon / okno), podpira
tipkovnico in miško (lebdenje izbere, klik potrdi) ter uporablja isto jedro pravil,
menije in `profile.json` kot terminalska različica. Vse stopnje, skini, napredek,
shramba in zaključni zasloni so enaki.

```bash
dotnet run --project src/Kaca.Gui -c Release            # celozaslonska igra
dotnet run --project src/Kaca.Gui -c Release -- --windowed
```

Slike (kača v 10 skinih, zmaj, okolja 9 tem, predmeti, ikona) so izvirne in lokalno
generirane s skriptom [`tools/generate_assets.py`](tools/generate_assets.py) (Python +
Pillow, samo razvojno orodje); končni PNG-ji so shranjeni v `src/Kaca.Gui/Assets/`.
Podrobnosti načrta so v [`docs/gui-plan.md`](docs/gui-plan.md).

Razvojni predogledi brez branja/pisanja profila:

```bash
dotnet run --project src/Kaca.Gui -c Release -- --demo main
dotnet run --project src/Kaca.Gui -c Release -- --demo levels|skins|howto|reset
dotnet run --project src/Kaca.Gui -c Release -- --demo game:7|complete:3|final
```

Samostojna objava (za namizno bližnjico):

```bash
dotnet publish src/Kaca.Gui/Kaca.Gui.csproj -c Release -o "$HOME/.local/share/kaca-gui"
```

Ciljni način za build in test (brez opozoril, z `-warnaserror`):

```bash
dotnet build Kaca.sln -warnaserror
dotnet test Kaca.sln
```

OpenSpec dokument se lahko preveri z `openspec openspec/kaca.oschema.json` ali z `check-jsonschema --schemafile openspec/openspec-schema.v1.1.json openspec/kaca.oschema.json`.

## Tipke in potek igre

| Tipka | Dejanje |
|-------|---------|
| Puščice / WASD | Izbira, premik in smeri kače (zanko max 2) |
| `P` | Pavza; nadaljaj po ponovnem zagonu |
| `R` | Ponovni zagon (isti seme, izbrani skin) – tudi med pavzo ali na zaslonu GameOver |
| `Esc` | Vrnitev v glavni meni (izhaj ali prekinitev poskusa) |
| `Enter` | Potrditev izbire, začetnega zagona stopnje, ponovnega zadnjega jabolka |
| `Q` | Izhod iz igre (grafična in terminalska različica) |
| `F11` | Preklop celotnega zaslona / okna (samo grafična različica) |

## Poteka vmesnika

Glavni meni (Igraj, Stopnje, Skini, Kako igrati, Ponastavi napredek, Izhod) z označenim izbranim
stavkom z `>`. Stopnje se izbirajo v 3×3 (Enter na zaklenjeni ne začne igro), skini v galeriji
10 z predogledi. Po LevelComplete se prikaže rezultat, novi najboljši rezultat in (če je
prvič odklenjen) novo odklenjen skina s predogledom; stopnja 9 prvič pa poudari končni zaključek
»Čestitke, Carska kača!«. Po GameOver se prikaže vzrok smrti, rezultat in najboljši rezultat.

## Stopnje

| # | Stopnja | Mreža | Hitrost | Jabolka | Robovi | Blokade | Mehanika |
|---|---------|-------|---------|---------|--------|---------|----------|
| 1 | Mladi travnik | 10×10 | 6 Hz | 6 | ovije | 0 | Brez ovir; robovi ovijejo |
| 2 | Sadovnjak | 12×12 | 7 Hz | 8 | ovije | 8 | 8 skal; robovi ovijejo |
| 3 | Kameniti most | 14×14 | 8 Hz | 10 | trdi | 12 | 12 skal; trdi robovi |
| 4 | Vrtinci | 14×14 | 9 Hz | 11 | trdi | 10 | 10 skal; 2 para portalov |
| 5 | Nočni gozd | 16×16 | 10 Hz | 12 | trdi | 14 | 14 skal; megla (Manhattan ≤ 4) |
| 6 | Ledena trdnjava | 16×16 | 11 Hz | 14 | trdi | 14 | 14 skal; 20 ledenih plošč (5 blokov 2×2) |
| 7 | Ognjeni rudnik | 18×18 | 12 Hz | 15 | trdi | 16 | 16 skal; 3 ognjene odprtine (cikel 24 tickov) |
| 8 | Kraljevi labirint | 18×18 | 13 Hz | 16 | trdi | 24 | 24 zidov labirinta; 2 stražarja na 10-poljskih zankah |
| 9 | Zmajev prestol | 20×20 | 14 Hz | 21 | trdi | 24 | 24 skal; 2 para portalov; 3 ognjene odprtine; Zmaj (dolžina 4, vsak 2. tick) |

Skupaj je v vseh stopnjah **113 jabolk**.

## Skini in odklepanje

| Nivo | Skin | Odklenjen z | Glava | Telo | Barve (glava / telo → rep / poudarek) | Učinek |
|------|------|-------------|-------|------|----------------------------------------|--------|
| 0 | **Zelena** | takoj (začetni) | `●` | `○` | `#4ADE80` / `#22C55E` → `#15803D` / `#BBF7D0` | brez |
| 1 | **Bakrena** | dokončana stopnja 1 | `◆` | `◇` | `#E8A06A` / `#C8753F` → `#8B4A24` / `#FFD8B0` | lesk |
| 2 | **Srebrna** | dokončana stopnja 2 | `✦` | `○` | `#F1F5F9` / `#CBD5E1` → `#8492A6` / `#FFFFFF` | bleščica |
| 3 | **Zlata** | dokončana stopnja 3 | `★` | `●` | `#FFD447` / `#F5B700` → `#A66A00` / `#FFF3B0` | lesk |
| 4 | **Smaragdna** | dokončana stopnja 4 | `❖` | `◆` | `#34D399` / `#10B981` → `#065F46` / `#A7F3D0` | bleščica |
| 5 | **Safirna** | dokončana stopnja 5 | `✧` | `○` | `#60A5FA` / `#3B82F6` → `#1E3A8A` / `#BFDBFE` | utrip |
| 6 | **Rubinska** | dokončana stopnja 6 | `♥` | `●` | `#FB7185` / `#EF4444` → `#7F1D1D` / `#FECDD3` | iskre |
| 7 | **Kraljevska** | dokončana stopnja 7 | `♛` | `●` | `#C084FC` / `#8B5CF6` → `#4C1D95` / `#FFD447` | krona |
| 8 | **Cesarska** | dokončana stopnja 8 | `♚` | `◆` | `#FFD447` / `#DC2626` → `#7F1D1D` / `#FFFBEB` | hermelin |
| 9 | **Carska** | dokončana stopnja 9 | `✹` | `●` | `#FFFFFF` / `#FFD447` → `#7C3AED` / `#7DF9FF` | avrora |

Vsak skin ima natančen pomen učinka (npr. `lesk` vsak tretji segment telesa, `bleščica` vsak četrti, `avrora` ciklični gradient po segmentih). V ASCII načinu vsi skini uporabljajo glavo `@` in telo `o`, barve pa se ohranijo, če jih terminal podpira.

**Pravilo napredka:** nov profil ima odklenjeno samo stopnjo 1 in skin Zelena. Prvo dokončanje stopnje `N` odklene stopnjo `N+1` (če obstaja) in skin z nivojem `N`. Ponovna zmaga ne podvaja odklopov, lahko pa izboljša najboljši rezultat. Zaklenjenih stopenj in skinov ni mogoče izbrati. Po stopnji 9 se prikaže končni zaključek.

## Shramba in točke v stopnjah

- Trajen napredek v lokalnem `profile.json`: dokončane stopnje, najboljši rezultati, odklenjeni skini, izbrani skin.
- Podatki o stopnji (npr. `KACA_DATA_DIR`) lahko bodo priloženi; ob defaultu se uporablja `ProfilePaths`.
- Poškodovana datoteka se varno shrani kot `profile.corrupt-*.json` in ustvari se nov profil.

## Konfiguracija zagona

```bash
# ASCII način
dotnet run --project src/Kaca.Cli -c Release -- --ascii

# ali sicer
KACA_ASCII=1 dotnet run --project src/Kaca.Cli -c Release

# seme
dotnet run --project src/Kaca.Cli -c Release -- --seed 42
```

## Preverjanje kakovosti

```bash
dotnet test Kaca.sln --collect:"XPlat Code Coverage"
```

Pokritost vrstic za `Kaca.Core` je nad 85 %. Poravka, matrika sledljivosti zahtev in testi je v [`docs/test-traceability.md`](docs/test-traceability.md).

## Struktura repozitorija

```text
kaca/
├── .github/workflows/dotnet-ci.yml        # restore/build(-warnaserror)/test na ubuntu/windows/macos
├── .github/workflows/validate-openspec.yml # OpenSpec v1.1 validacija
├── Kaca.sln
├── Directory.Build.props                  # .NET 10, C# 14, TreatWarningsAsErrors
├── openspec/                             # kaca.oschema.json, uradna shema
├── docs/gui-plan.md                      # načrt grafične različice (tehnologija, grafika, struktura)
├── src/Kaca.Core/                        # pravila, leveli, mehanike, skini, RenderBuffer
├── src/Kaca.Cli/                         # Program, AppHost, MenuController, GameLoop, AnsiRenderer
├── src/Kaca.Gui/                         # Avalonia grafična različica (GameWindow, GameSurface, risarji, Assets)
├── tests/Kaca.Tests/                     # xUnit: unit, e2e, determinism, journey, UI, Gui
└── tools/generate_assets.py              # generator izvirnih slik za Kaca.Gui (Pillow)
```

## Pot do profile datoteke

Podjetnik uporablja podatke v `KACA_DATA_DIR` (ali privzet `ProfilePaths.GetDataDirectory()`). Po defaultu je datoteka v lokalnem rasporednom imenu pod imenom projekta. Poškodovan profil se varno shrani kot `profile.corrupt-*.json`.
