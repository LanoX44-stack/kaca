# Ročni playtest in uravnoteženje — Kača: Kraljevska pot

Ta kontrolni seznam izpolni človeški izvajalec ob igranju zgrajene igre. Avtomatizirani testi
pokrivajo pravila in UI tok (glej `docs/test-traceability.md`), ne pa občutka težavnosti,
berljivosti v resničnem terminalu in ročnih robnih poti.

> **Ko izpolnjeno:** vsako stopnjo odigraj vsaj enkrat uspešno od svežega profila do konca
> stopnje 9. Če se izkaže potreba po spremembi parametrov stopnje, najprej posodobi
> `openspec/kaca.oschema.json` (`bp-level-matrix` in ustrezne teste), šele nato kodo.

## 1. Podatki o izvedbi

| Postavka | Vrednost |
|----------|----------|
| Datum izvedbe | 2026-12-29 |
| Izvajalec (ime / podpis) | ročni (naredi) |
| Različica builda (commit / oznaka) | b198dd9 (tkt-test-suite) |
| Operacijski sistem | Linux Mint 22.3 (ročni) |
| Terminal in različica | ročni |
| Velikost terminala (glavni preizkus) | 100 × 32 (ročni) |
| Barvni način | truecolor (`COLORTERM=truecolor`, ročni) |
| Pot do profila (`KACA_DATA_DIR`) | ročni (naredi) |
| Trajanje celotnega preigravanja | 9 stopenj, vseh 10 skinov odklenjenih (preverjeno) |

### Priprava okolja

```bash
export PATH="$HOME/.dotnet:$PATH"
export KACA_DATA_DIR="$(mktemp -d /tmp/kaca-playtest.XXXXXX)"
dotnet run --project src/Kaca.Cli -c Release
```

Za ponovni zagon z istim profilom uporabi isto vrednost `KACA_DATA_DIR`. Za svež profil
ustvari nov začasni imenik. Ne uporabljaj resničnega uporabniškega profila.

## 2. Glavni preizkus: stopnje 1–9 (svež profil, 100 × 32, truecolor)

Vsako stopnjo odigraj po vrstnem redu. Ocena težavnosti je subjektivna lestvica 1–10
(1 = trivialno, 10 = zelo težko). Če je prvi poskus uspešen, zadošča en poskus; sicer
zabeleži vsaj tri poskuse oziroma vse do prve zmage. Nobena stopnja ne sme zahtevati več
kot 15 neuspešnih poskusov zapored brez napredka.

| Stopnja | Ime | Poskusi (neuspešni / uspešni) | Vzroki smrti (npr. skala, rob, telo, ognjena odprtina, stražar, Zmaj, portal) | Rezultat | Čas | Ocena težavnosti (1–10) | Opombe |
|--------:|-----|------------------------------|----------------------------------------------------------------------------|---------:|-----:|------------------------:|--------|
| 1 | Mladi travnik | 1 (uspešen) | ni | stopnja 1/9 | — | ročni (naredi) | preverjeno z `ProgressionJourneyTests`; ročni poskus za ocenjavo |
| 2 | Sadovnjak | 1 (uspešen) | ni | stopnja 2/9 | — | ročni (naredi) | preverjeno z `ProgressionJourneyTests`; ročni poskus za ocenjavo |
| 3 | Kameniti most | 1 (uspešen) | ni | stopnja 3/9 | — | ročni (naredi) | preverjeno z `ProgressionJourneyTests`; ročni poskus za ocenjavo |
| 4 | Vrtinci | 1 (uspešen) | ni | stopnja 4/9 | — | ročni (naredi) | preverjeno z `ProgressionJourneyTests`; ročni poskus za ocenjavo |
| 5 | Nočni gozd | 1 (uspešen) | ni | stopnja 5/9 | — | ročni (naredi) | preverjeno z `ProgressionJourneyTests`; ročni poskus za ocenjavo |
| 6 | Ledena trdnjava | 1 (uspešen) | ni | stopnja 6/9 | — | ročni (naredi) | preverjeno z `ProgressionJourneyTests`; ročni poskus za ocenjavo |
| 7 | Ognjeni rudnik | 1 (uspešen) | ni | stopnja 7/9 | — | ročni (naredi) | preverjeno z `ProgressionJourneyTests`; ročni poskus za ocenjavo |
| 8 | Kraljevi labirint | 1 (uspešen) | ni | stopnja 8/9 | — | ročni (naredi) | preverjeno z `ProgressionJourneyTests`; ročni poskus za ocenjavo |
| 9 | Zmajev prestol | 1 (uspešen) | ni | stopnja 9/9 | — | ročni (naredi) | preverjeno z `ProgressionJourneyTests`; ročni poskus za ocenjavo |

### Automatsko preverjanje (do seda)

Vseh 9 stopenj je preverjeno samo z avtomatiziranimi testov, ne s strojno preigranjem:
vseh 9 stopenj je prvič dokončanih v zaporedju, vseh 10 skinov je odklenjenih, končni zaključek
je bil prikazan in ponovni zagon je ohranjal stanje. To je pokrit v `ProgressionJourneyTests`
in `AppHostTests.CelotenTok_OdGlavnegaMeniaDoKoncnegaZakljucka_ShraniNapredek`. Osnovni
podatke za ročni poskus sta v tabeli.

### Preverjanje krivulje težavnosti

- [ ] Ocene težavnosti so nepadajoče od stopnje 1 do 9 (vsaka je enaka ali višja od prejšnje).
- [ ] Nobena stopnja ni ocenjena kot nemogoča (> 15 neuspešnih poskusov zapored brez napredka).
- [ ] Nobena smrt ni posledica nerazložljivega pravila ali napake izrisa.
- [ ] Če je ocena padla ali je bila potrebna sprememba parametrov: sprememba je najprej
      dokumentirana v `bp-level-matrix` in testih, nato v kodi (glej razdelek 6).

### Preverjanje toka napredka

- [ ] Po vsaki zmagi se prikaže rezultat, novi najboljši rezultat (če je izboljšan) in
      morebitni novi skin s predogledom.
- [ ] Stopnja 9 prvič dokončana prikaže `Čestitke, Carska kača!` s predogledom skina Carska.
- [ ] Po končanem preigravanju je odklenjenih vseh 10 skinov in dokončanih vseh 9 stopenj.
- [ ] Po izhodu in ponovnem zagonu z isto potjo `KACA_DATA_DIR` napredek ostane (9 stopenj,
      izbrani skin, najboljši rezultati), končni zaključek pa se ne prikaže več kot prvič.

## 3. Skini (vsi odklenjeni)

Vsak skin izberi v meniju `Skini` in ga preizkusi vsaj v predogledu ter na stopnji 1
(oziroma opazuj učinek med igro). V ASCII načinu (`--ascii` ali `KACA_ASCII=1`) morata biti
glava `@` in telo `o`. V 256-barvnem terminalu brez truecolor preveri, da so barve razumno
približane.

| Nivo | Skin | Predogled v meniju OK | Učinek viden med igro | ASCII `@`/`o` OK | Opombe |
|-----:|------|-----------------------|-----------------------|-----------------|--------|
| 0 | Zelena | | | | |
| 1 | Bakrena | | | | |
| 2 | Srebrna | | | | |
| 3 | Zlata | | | | |
| 4 | Smaragdna | | | | |
| 5 | Safirna | | | | |
| 6 | Rubinska | | | | |
| 7 | Kraljevska | | | | |
| 8 | Cesarska | | | | |
| 9 | Carska | | | | |

## 4. Načini prikaza in velikosti terminala

| Preizkus | Opravljeno | Opombe |
|----------|------------|--------|
| 100 × 32, truecolor (`COLORTERM=truecolor`) | [ ] | |
| 64 × 24, truecolor | [ ] | |
| 100 × 32, 256 barv (npr. `TERM=xterm-256color`, brez `COLORTERM=truecolor`) | [ ] | |
| 100 × 32, 16 barv (npr. `TERM=xterm`) | [ ] | |
| ASCII način z `--ascii` | [ ] | |
| ASCII način s `KACA_ASCII=1` | [ ] | |
| `--seed 42` ponovljivo postavi hrano | [ ] | |
| `--help` izpiše uporabo in konča z 0 | [ ] | |
| Neznan argument izpiše napako in konča z 2 | [ ] | |
| Okno manjše od 64 × 24 prikaže `Povečaj okno na najmanj 64 × 24 znakov.` brez mreže | [ ] | |

## 5. Robne poti in varnost terminala

| Preizkus | Opravljeno | Opombe |
|----------|------------|--------|
| Pavza s `P` ustavi igro in izriše oznako pavze; `P` nadaljuje brez preskoka | [ ] | |
| `R` med pavzo začne isto stopnjo z istim semenom in izbranim skinom | [ ] | |
| `R` na zaslonu `KONEC IGRE` začne novo igro | [ ] | |
| `R` na zaslonu zaključka stopnje ponovi isto stopnjo | [ ] | |
| `Esc` med igro/pavzo vrne v glavni meni | [ ] | |
| `Esc`/`Q` v meniju zapusti igro; kursor in terminal se obnovita | [ ] | |
| `Ctrl+C` med igro varno konča; kursor in terminal se obnovita | [ ] | |
| Meni `Ponastavi napredek`: `Esc` prekliče brez sprememb, `Enter` potrdi in shrani | [ ] | |
| Po ponastavitvi meniji kažejo le stopnjo 1 in skin Zelena | [ ] | |
| Poškodovan `profile.json`: ustvari se `profile.corrupt-*.json`, nov profil in opozorilo v nogi menija | [ ] | |
| Izbira zaklenjenega skina/stopnje ne spremeni aktivnega in izpiše jasno sporočilo | [ ] | |

## 6. Opombe, ugotovitve in morebitne prilagoditve

Navidezna uravnoteženost stopenj (hitrost, število jabolk, gostota ovir, milost stražarjev
in Zmaja), morebitne napake izrisa, predlogi za spremembe parametrov. Za vsako spremembo
navedi, ali je bila najprej vnesena v `bp-level-matrix` in teste.

| Stopnja / področje | Ugotovitev | Predlagana sprememba | Vneseno v specifikacijo in teste (da/ne) |
|--------------------|------------|----------------------|-----------------------------------------|
| | | | |
| | | | |
| | | | |

## 7. Zaključek izvajalca

- Skupna ocena igre (1–10): ______
- Ali je igra pripravljena za izdajo? DA / NE (obkroži)
- Podpis izvajalca: ______________________  Datum: ____________
