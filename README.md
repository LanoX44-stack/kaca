# Kača: Kraljevska pot

Predlog igre **kača** v **C# (.NET 10)**, zapisan kot izvršljiva **[OpenSpec v1.1](https://openspec.tech)** specifikacija. Cilj je klasična terminalna kača z **9 stopnjami od lažjega do težjega** in **10 skini**, od katerih **9 odklenete z dokončanjem stopenj** – od preproste Zelene do carske avrora-kače.

> **Stanje:** predlog / načrt (`planning`). Igra še ni implementirana; ta repozitorij vsebuje popoln, strojno preverljiv načrt, po katerem jo je mogoče zgraditi. Edini vir resnice je [`openspec/kaca.oschema.json`](openspec/kaca.oschema.json).

## Kaj je v predlogu

- **9 stopenj** (`level-1` … `level-9`) z naraščajočo mrežo (10×10 → 20×20), hitrostjo (4 → 12 Hz), številom jabolk (5 → 16) in novimi mehanikami.
- **10 skinov** (`skin-zelena` … `skin-carska`): začetna Zelena je na voljo takoj, nato Bakrena, Srebrna, Zlata, Smaragdna, Safirna, Rubinska, Kraljevska, Cesarska in nazadnje **Carska**. Vsak nivo `N` (1–9) se odklene z dokončanjem stopnje `N`.
- **Skini so samo kozmetični** – ne vplivajo na hitrost, trke, točke ali vidnost.
- **Trajen napredek** v lokalnem `profile.json`: dokončane stopnje, najboljši rezultati, odklenjeni skini, izbrani skin. Zapis je atomski, poškodovana datoteka pa se varno shrani kot `profile.corrupt-*.json`.
- **Slovenski terminalski vmesnik**: glavni meni, izbira stopenj 3×3, galerija skinov s predogledi, HUD, pavza, zaključni zaslon z razkritjem skina in končni zaključek **»Čestitke, Carska kača!«**.
- **Tehnična osnova:** .NET 10 LTS / C# 14, trije projekti (`Kaca.Core`, `Kaca.Cli`, `Kaca.Tests`), brez runtime NuGet odvisnosti, ANSI izris s truecolor/256/16/brez barv in ASCII načinom, xUnit testi z najmanj 85 % pokritostjo jedra.

## Stopnje

| # | Stopnja | Mreža | Hitrost | Jabolka | Robovi | Blokade | Mehanika |
|---|---------|-------|---------|---------|--------|---------|----------|
| 1 | Mladi travnik | 10×10 | 4 Hz | 5 | ovije | 0 | Brez ovir; robovi ovijejo |
| 2 | Sadovnjak | 12×12 | 5 Hz | 7 | ovije | 4 | 4 skale; robovi ovijejo |
| 3 | Kameniti most | 14×14 | 6 Hz | 9 | trdi | 8 | 8 skal; trdi robovi |
| 4 | Vrtinci | 14×14 | 7 Hz | 10 | trdi | 8 | 8 skal; 2 para portalov |
| 5 | Nočni gozd | 16×16 | 8 Hz | 11 | trdi | 10 | 10 skal; megla (Manhattan ≤ 4) |
| 6 | Ledena trdnjava | 16×16 | 9 Hz | 12 | trdi | 10 | 10 skal; 20 ledenih plošč (5 blokov 2×2) |
| 7 | Ognjeni rudnik | 18×18 | 10 Hz | 13 | trdi | 12 | 12 skal; 3 ognjene odprtine (cikel 24 tickov) |
| 8 | Kraljevi labirint | 18×18 | 11 Hz | 14 | trdi | 24 | 24 zidov labirinta; 2 stražarja na 10-poljskih zankah |
| 9 | Zmajev prestol | 20×20 | 12 Hz | 16 | trdi | 20 | 20 skal; 2 para portalov; 3 ognjene odprtine; Zmaj (dolžina 4, vsak 2. tick) |

Skupaj je v vseh stopnjah **97 jabolk**. Podrobna pravila, vrstni red tickov in fiksni zemljevid stopnje 8 so v blueprintu `bp-level-matrix` znotraj OpenSpec dokumenta.

1. **Mladi travnik** – brez ovir, robovi ovijejo; učni poligon za osnovni občutek.
2. **Sadovnjak** – prve štiri skale; še vedno ovijajoči robovi.
3. **Kameniti most** – trdi robovi in osem skal; od tu naprej je vsak dotik roba usoden.
4. **Vrtinci** – dva para portalov, ki v istem ticku preskočita glavo na partnersko polje.
5. **Nočni gozd** – megla: polna vidnost le štiri polja (Manhattan) okoli glave, statična terra pa ostane v spominu zatemnjena.
6. **Ledena trdnjava** – pet ledenih plošč 2×2; če se tick začne na ledu, kača zdrsne še eno polje naprej.
7. **Ognjeni rudnik** – tri ognjene odprtine v 24-ticknem ritmu: mirno → opozorilo → izbruh → ohlajanje.
8. **Kraljevi labirint** – fiksnih 24 zidov in dva stražarja, ki po dveh sekundah milosti krožita vsak po svoji 10-poljski zanki.
9. **Zmajev prestol** – veliki finale: 20 skal, dva para portalov, tri ognjene odprtine in Zmaj, ki se vsak drugi tick po najkrajši poti požene proti jabolku.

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

Vsak skin ima v OpenSpec blueprintu `bp-skin-ladder` še natančen pomen učinka (npr. `lesk` vsak tretji segment telesa, `bleščica` vsak četrti, `avrora` ciklični gradient po segmentih). V ASCII načinu vsi skini uporabljajo glavo `@` in telo `o`, barve pa se ohranijo, če jih terminal podpira.

**Pravilo napredka:** nov profil ima odklenjeno samo stopnjo 1 in skin Zelena. Prvo dokončanje stopnje `N` odklene stopnjo `N+1` (če obstaja) in skin z nivojem `N`. Ponovna zmaga ne podvaja odklopov, lahko pa izboljša najboljši rezultat. Zaklenjenih stopenj in skinov ni mogoče izbrati. Po stopnji 9 se prikaže končni zaključek, vseh 9 stopenj in vseh 10 skinov pa ostane odklenjenih.

## Tehnična slika

```mermaid
flowchart LR
  subgraph CLI["Kaca.Cli (terminalni adapter)"]
    Input["ConsoleInputSource + KeyMapper"]
    Loop["GameLoop (60 FPS, ticki po SpeedHz)"]
    Menu["MenuController + AppHost"]
    Renderer["AnsiRenderer"]
    Store["JsonProgressStore"]
  end
  subgraph Core["Kaca.Core (pravila, brez System.Console)"]
    Engine["GameEngine (deterministični Step)"]
    Levels["LevelCatalog + LevelBuilder + LevelValidator"]
    Mechanics["Portali · megla · led · odprtine · stražarja · Zmaj"]
    Skins["SkinCatalog + RenderBuffer + učinki"]
    Progress["ProgressionService"]
  end
  Input --> Loop --> Engine
  Engine --> Levels
  Engine --> Mechanics
  Engine --> Skins
  Menu --> Loop
  Menu --> Progress
  Progress --> Store
  Skins --> Renderer
  Renderer --> Loop
```

Ključne odločitve so zapisane v ADR-001 (`bp-adr-terminal`): zakaj .NET 10 konzola, ANSI izris, deterministično jedro z injiciranim časom in naključjem ter lokalni JSON profil. `GameEngine.Step` obdela natanko en tick v dokumentiranem vrstnem redu, zato je vse mehanike in napredek mogoče testirati brez terminala.

## Kako preveriti predlog

Specifikacija je strojno preverljiva. Uradna shema OpenSpec v1.1 je pripeta v `openspec/openspec-schema.v1.1.json`, zato preverjanje deluje brez interneta. Uporabiš lahko katerega koli od dveh načinov:

```bash
# 1. z validatorjem OpenSpec Format v1.1, če je nameščen
openspec openspec/kaca.oschema.json

# 2. brez njega: uradna JSON Schema + check-jsonschema
python3 -m pip install check-jsonschema
check-jsonschema --schemafile openspec/openspec-schema.v1.1.json openspec/kaca.oschema.json
```

Uspešno preverjanje izpiše `✓ Valid OpenSpec (v1.1) — json` oziroma `ok -- validation done`.

## Načrt izvedbe

Predlog razčlenjuje delo na **5 epikov, 16 kart in 6 blueprintov** (ocena **29 h 20 min ≈ 29,3 h**). Vsaka karta ima sprejemne kriterije, korake implementacije, seznam datotek, testna vrata in odvisnosti; graf odvisnosti je acikličen in ga preverja tudi priprava dokumenta.

| Epik | Kaj prinese | Karte | Ocena |
|------|-------------|-------|-------|
| `ep-foundation` | .NET 10 rešitev, domenski model, deterministični `GameEngine` | 3 | 4 h 45 min |
| `ep-levels` | 9 stopenj, `LevelBuilder`/`LevelValidator`, portali, megla, led, odprtine, stražarja, Zmaj | 4 | 8 h 10 min |
| `ep-skins` | 10 skinov, odklepanje, atomski JSON profil, `RenderBuffer` z učinki | 3 | 5 h 15 min |
| `ep-cli` | ANSI izris, 60 FPS zanka, vnos, slovenski meniji in zaključni zasloni | 3 | 6 h 40 min |
| `ep-quality` | testna mreža (≥ 85 % pokritosti jedra), ročni playtest, CI na treh OS, README | 3 | 4 h 30 min |
| **Skupaj** | **5 epikov, 16 kart, 6 blueprintov** | **16** | **29 h 20 min** |

Priporočeni vrstni red: `tkt-solution-scaffold` → `tkt-domain-model` → `tkt-engine-core` → `tkt-level-catalog` → mehanike → skini in napredek → `RenderBuffer` → CLI → kakovost. Podroben potek, odvisnosti in vsebina kart so v [`openspec/kaca.oschema.json`](openspec/kaca.oschema.json) (razdelka `epics` in `blueprints`).

## Struktura repozitorija zdaj

```text
kaca/
├── README.md
├── .gitignore
└── openspec/
    ├── kaca.oschema.json          # predlog (OpenSpec v1.1)
    └── openspec-schema.v1.1.json  # uradna shema za lokalno preverjanje
```

Po implementaciji se po načrtu dodajo `Kaca.sln`, `Directory.Build.props`, `src/Kaca.Core`, `src/Kaca.Cli`, `tests/Kaca.Tests`, `docs/playtest-checklist.md` ter workflowa `.github/workflows/validate-openspec.yml` in `.github/workflows/dotnet-ci.yml`.

## Izven obsega predloga

Večigralski način, spletni strežnik in računi, sinhronizacija v oblaku, grafični pogon, zvok, trgovina s skini, urejevalnik stopenj, lokalizacija v druge jezike ter igranje z igralno palico ali miško.

## Spreminjanje predloga

1. Spremeni [`openspec/kaca.oschema.json`](openspec/kaca.oschema.json) (ali pripadajoče blueprinte) in po potrebi README.
2. Zaženi `openspec openspec/kaca.oschema.json` oziroma `check-jsonschema` ukaz zgoraj.
3. Pred oddajo zaženi validator; dokument mora biti veljaven.

Pri implementaciji velja pravilo: če se spremeni obseg (število stopenj, skinov, mehanika, številka), se najprej posodobi specifikacija in šele nato koda.
