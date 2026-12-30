# Matrika sledljivosti: zahteve in sprejemni kriteriji → testi

Ta matrika povezuje vsak sprejemni kriterij iz `openspec/kaca.oschema.json` z avtomatiziranimi
xUnit testi. Ročni koraki iz `tkt-playtest-balance` so izvedeni 2026-12-30 (ročni playtest:
asistent, dejanski metod = avtomatizirani tester/bot z 30 semen na stopnjo (načini expert,
average, planner) + GUI preizkus; rezultati v `docs/playtest-checklist.md`).

Stanje ob zadnjem preverjanju:

- `dotnet test Kaca.sln`: **260 uspešnih, 0 neuspešnih** (trajanje ~8 s, brez omrežja po obnovi paketov).
- `dotnet test Kaca.sln --collect:"XPlat Code Coverage"`: pokritost vrstic **`Kaca.Core` = 90,7 %**
  (cilj ≥ 85 %), pokritost vej 85,3 %. Izključene so le generirane datoteke in avtomatske lastnosti
  zapisov brez logike.

## req-gameplay (Klasična kača z determinističnim obnašanjem)

| AC | Opis | Testi |
|----|------|-------|
| `ac-game-move` | Glava se premakne za eno polje, rep se skrajša | `GameEngineTests.Step_PovecaTick_InPremakneGlavo` |
| `ac-game-no-reverse` | Obrat za 180° je zavrnjen | `GameEngineTests.Vnos_ZavrneObratInUporabiDveCakajociSmeri` |
| `ac-game-grow` | Jabolko doda dolžino, točke in novo jabolko | `GameEngineTests.JedenjeJabolka_PovecaDolzino_Točke_InPostaviNovoJabolko`, `FogOfWarTests.Fog_5x5ZacetnoObmocje_PrvoJabolkoZunajObmocja` |
| `ac-game-complete` | Zadnje jabolko takoj dokonča stopnjo | `GameEngineTests.ZadnjeJabolko_TakojDokoncaStopnjo_ZBonusom`, `IceTilesTests.Ice_PrviKorakPojéZadnjeJabolko_StopnjaTakojDokoncana_BrezDrugegaKoraka` |
| `ac-game-tail` | Rep, ki se umika, je prost; sicer smrtonosen | `GameEngineTests.RepKiSeUmika_JeDovoljenCilj`, `GameEngineTests.JabolkoNaRepu_KiSeNeUmika_JeTrk`, `CollisionRulesTests.OccupiesSnake_UpoStevaRepKiSeUmika` |

## req-nine-levels (Devet stopenj od lažjega do težjega)

| AC | Opis | Testi |
|----|------|-------|
| `ac-levels-count` | Natanko 9 stopenj 1–9, unikatni ID-ji in imena | `LevelCatalogTests.Katalog_UstrezaNormativniTabeli`, `CatalogGuardTests.KatalogStopenj_MoraImetiNatanko9StopenjVRedu` |
| `ac-levels-config` | Mreža, hitrost, jabolka, robovi in blokade po matriki | `LevelCatalogTests.Katalog_UstrezaNormativniTabeli`, `LevelCatalogTests.VsakaStopnja_ImaNatankoPredpisaneMehanike`, `LevelBeatabilityTests.VseStopnje_SoPremagljive_ZDeterministicnomBotom` |
| `ac-levels-start` | Kača dolžine 3, glava na (W/2, H/2), smer desno, 5×5 brez blokad | `LevelCatalogTests.VsakaStopnja_SeZgradiInPrestaneValidator`, `LevelCatalogTests.VsakaStopnja_ImaNatankoPredpisaneMehanike`, `FogOfWarTests.Fog_5x5ZacetnoObmocje_PrvoJabolkoZunajObmocja` |
| `ac-levels-chain` | Stopnja N+1 se odklene; po stopnji 9 končni zaključek | `ProgressionServiceTests.ZaporednoDokoncanjeStopenj1do9_OdklepaVse`, `MenuControllerTests.FinalniZakljucek_PrvicSamoEnkrat`, `AppHostTests.CelotenTok_OdGlavnegaMeniaDoKoncnegaZakljucka_ShraniNapredek` |
| `ac-levels-food` | Jabolko nikoli na kači, skali, portalu, nevarnosti, patrulji | `LevelCatalogTests.FoodBlocked_NeVsebujeLedInNeDovoliJabolkaNaSkalah`, `FogOfWarTests.Fog_5x5ZacetnoObmocje_PrvoJabolkoZunajObmocja`, `GuardsTests.Strazarji_NikoliNisoKandidatZaJabolko`, `DragonAITests.ZacetniSegmentiZmaja_SoRezerviraniInLocijiviPoOdklepu` |

## req-special-mechanics (Posebne mehanike stopenj 4–9)

| AC | Opis | Testi |
|----|------|-------|
| `ac-mech-portal` | Teleport na partnerja, brez ponovnega sprožitve v istem ticku | `PortalsTests.Portal_Teleport_SameStep_NoRetrigger`, `PortalsTests.Portal_IsTriggeredOnlyOncePerStep_EvenIfPartnerIsAlsoPortal`, `PortalsTests.Portal_ExitNextTick_ContinuesCurrentDirection` |
| `ac-mech-portal-blocked` | Blokiran izhod portala pomeni smrt | `PortalsTests.Portal_PartnerBlocked_GameOver_PortalBlocked`, `PortalsTests.Portal_ExitBlockedNextTick_DiesAsNormal` |
| `ac-mech-fog` | Skrita dinamika in zatemnjena videna statična terra | `FogOfWarTests.Fog_Spomin_NaSkalo_JeRemembered`, `FogOfWarTests.Fog_DinamicnaVsebina_JeHidden_DoklerNiBlizu`, `FogOfWarTests.Fog_Engine_BeležiVidenoStatičnoTerro`, `RenderBufferTests.Megla_SpoštujeVidnostInNeRazkrijeDinamike` |
| `ac-mech-ice` | Dva koraka na ledu; po zmagi brez drugega koraka | `IceTilesTests.Ice_DvaKoraka_VEnemTicku`, `IceTilesTests.Ice_DrugiKorakUporabiNovoSmerIzVnosa`, `IceTilesTests.Ice_PrviKorakPojéZadnjeJabolko_StopnjaTakojDokoncana_BrezDrugegaKoraka` |
| `ac-mech-ice-collision` | Smrt na drugem koraku po premiku na prvega | `IceTilesTests.Ice_SmrtNaDrugemKoraku_Skala_GlavaNaPrvemPolju`, `IceTilesTests.Ice_SmrtNaDrugemKoraku_Rob`, `IceTilesTests.Ice_SmrtNaDrugemKoraku_LastnoTelo` |
| `ac-mech-vents` | Faze odprtine: opozorilo 14–18, izbruh 19–21, ohlajanje 22–23 | `FireVentsTests.Faze_13_14_18_19_21_22_23_24`, `FireVentsTests.DisplayGlyph_UstrezaFazi`, `RenderBufferTests.Odprtina_SpreminjaGlifGledeNaFazo` |
| `ac-mech-vents-death` | Smrt med izbruhom na odprtini | `FireVentsTests.Engine_SmrtNaTelesuObIzbruhu`, `FireVentsTests.Engine_IzbruhNaGlaviOdprtine_Umre`, `FireVentsTests.Engine_VarenTick_NaOdprtiniNeUmre` |
| `ac-mech-guards` | Stražarji po zanki in smrt ob dotiku | `GuardsTests.Engine_MilostInPrviPremikPriStopnji8`, `GuardsTests.Engine_GlavaSePremakneNaStrazarja_GuardCollision`, `GuardsTests.Engine_StrazarStopiNaTelo_GuardCollision`, `GuardsTests.Zanka_CiklicnoNaprej` |
| `ac-mech-dragon` | Zmaj po najkrajši poti do jabolka, kraja in smrt ob dotiku | `DragonAITests.BFS_VrstniRedSosedov_GorDesnoDolLevo`, `DragonAITests.Engine_MilostInPrviPremikPriStopnji9`, `DragonAITests.Engine_GlavaNaZmaja_DragonCollision`, `DragonAITests.Engine_BrezPoti_ZmajMiruje`, `GameEngineTests` (scenarij z jabolki) |

## req-skins (Deset vizualnih skinov z naraščajočim prestižem)

| AC | Opis | Testi |
|----|------|-------|
| `ac-skins-count` | Natanko 10 skinov, nivoji 0–9, unikatni ID-ji in imena po blueprintu | `SkinCatalogTests.Katalog_UstrezaBlueprintuLestvice`, `CatalogGuardTests.KatalogSkinov_MoraImetiNatanko10SkinovOdNivoja0Do9` |
| `ac-skins-unlock-map` | UnlockLevel N se ujema s stopnjo level-N | `SkinCatalogTests.Odklepanje_JeVezanoNaIstoimenskoStopnjo`, `ProgressionServiceTests.PrvaDokoncanaStopnja1_OdkleniStopnjo2InBakreno`, `ProgressionServiceTests.ZaporednoDokoncanjeStopenj1do9_OdklepaVse` |
| `ac-skins-cosmetic` | Stanje, točke in izid neodvisni od skina | `RenderBufferTests.Gradnja_JeDeterministicnaInNeSpreminjaPosnetka`, `SkinEffectTests.VsiUcinki_ObTick10DelujejoINeSpreminjajoPravil`, `DeterminismTests.Stopnja9_IstiScenarijInSeme_TrijeTekiSoEnaki` |
| `ac-skins-fallback` | ASCII: glava `@`, telo `o`, brez ne-ASCII znakov, barve se ohranijo | `SkinCatalogTests.AsciiNadomestki_SoVednoEnaki_NeGledeNaSkin`, `RenderBufferTests.AsciiNacin_VsiZnakiSoPod128InUstrezniGlifi`, `AnsiRendererTests.AsciiNacin_UporabljaAsciiOkvir` |

## req-progression (Odklepanje izključno z reševanjem stopenj)

| AC | Opis | Testi |
|----|------|-------|
| `ac-prog-fresh` | Začetni profil: brez dokončanih, le stopnja 1 in Zelena | `ProgressionServiceTests.NovProfil_ImaZacetnoStanje`, `ProgressionJourneyTests.PotovanjeOdNovegaProfilaDoVsehSkinov_OhraniStanjePoPonovnemZagonu` |
| `ac-prog-complete` | N dokončana, N+1 in skin N odklenjena, najboljši ≥ S | `ProgressionServiceTests.PrvaDokoncanaStopnja1_OdkleniStopnjo2InBakreno`, `ProgressionJourneyTests.PotovanjeOdNovegaProfilaDoVsehSkinov_OhraniStanjePoPonovnemZagonu` |
| `ac-prog-idempotent` | Ponovno dokončanje ne odklepa znova; najboljši le navzgor | `ProgressionServiceTests.PonovnoDokoncanje_NeOdklepaZnova_InSpremeniNajboljsegaSamoNavzgor`, `MenuControllerTests.ZakljucekStopnje_PrvicPrikazeOdklenjenoInPonovnoBrez` |
| `ac-prog-select-skin` | Izbira zaklenjenega skina zavrnjena z jasnim sporočilom | `ProgressionServiceTests.IzbiraZaklenjenegaSkina_JeZavrnjena_ProfOstaneNespremenjen`, `AppHostTests.IzbiraZaklenjenegaSkina_NeSpremeniProfilaInNeShrani` |
| `ac-prog-reset` | Ponastavitev vrne začetni profil in ga shrani | `ProgressionServiceTests.Reset_VrneZacetniProfil`, `AppHostTests.Ponastavitev_PreklicNespremeni_PotrditevShraniInTakojPosodobiMenije` |

## req-persistence (Zanesljivo shranjevanje napredka)

| AC | Opis | Testi |
|----|------|-------|
| `ac-persist-roundtrip` | Naloženi profil je globoko enak shranjenemu | `JsonProgressStoreTests.ShraniInNalozi_OhraniGlobokoEnakost` |
| `ac-persist-atomic` | Pisanje prek `profile.json.tmp` in premik čez cilj | `JsonProgressStoreTests.Shranjevanje_JeAtomskoPrekZacasneDatoteke`, `JsonProgressStoreTests.ShranjevanjeObNapaki_CiljnaDatotekaOstaneNespremenjena` |
| `ac-persist-corrupt` | Poškodovana datoteka v varnostno kopijo, nov profil, nadaljevanje v meniju | `JsonProgressStoreTests.NapacenJson_SePreimenujeVBackupInUstvariNovProfil`, `JsonProgressStoreTests.NapacnaRazlicicaSheme_SeObnovi`, `JsonProgressStoreTests.NeveljavnaVsebinaProfila_SeObnovi`, `AppHostTests.PokvarjenProfil_OpzoriloVGlavnemMeniju` |
| `ac-persist-missing` | Manjkajoča datoteka ustvari in shrani nov profil | `JsonProgressStoreTests.ManjkajocaDatoteka_UstvariNovProfilInGaShrani` |

## req-terminal-ui (Slovenski terminalski vmesnik)

| AC | Opis | Testi |
|----|------|-------|
| `ac-ui-menu` | Šest slovenskih možnosti, izbrana označena z `>` | `MenuControllerTests.GlavniMeni_ImaSestSlovenskihMoznosti_InZnacnoIzbrano`, `AppHostTests.CelotenTok_OdGlavnegaMeniaDoKoncnegaZakljucka_ShraniNapredek` |
| `ac-ui-level-select` | Stopnja 1 dokončana z rezultatom, 2 izbirna, 3–9 zaklenjene | `MenuControllerTests.Stopnje_3x3_PrikazeDokoncanoIzbirnoInZaklenjeno`, `AppHostTests.Stopnje_EnterNaZaklenjenoStopnjo_NeZazeneIgre` |
| `ac-ui-lock` | Zaklenjena stopnja se ne zažene, sporočilo `Dokonči stopnjo N-1`, fokus ostane | `MenuControllerTests.Stopnje_3x3_PrikazeDokoncanoIzbirnoInZaklenjeno`, `AppHostTests.Stopnje_EnterNaZaklenjenoStopnjo_NeZazeneIgre` |
| `ac-ui-level-complete` | Rezultat, novi najboljši, nov skin s predogledom, Naprej/R/Esc | `MenuControllerTests.ZakljucekStopnje_PrvicPrikazeOdklenjenoInPonovnoBrez`, `AppHostTests.CelotenTok_OdGlavnegaMeniaDoKoncnegaZakljucka_ShraniNapredek`, `AppHostTests.PonovniZagonNaZaslonuZakljucka_ZazeneIstoStopnjo` |
| `ac-ui-final` | Čestitka, Carska kača, predogled Carske, vrnitev z Esc | `MenuControllerTests.FinalniZakljucek_PrvicSamoEnkrat`, `AppHostTests.CelotenTok_OdGlavnegaMeniaDoKoncnegaZakljucka_ShraniNapredek` |
| `ac-ui-too-small` | Opozorilo `Povečaj okno na najmanj 64 × 24 znakov.` brez izrisa mreže | `AnsiRendererTests.PremajhnoOkno_VrneTooSmallInIzriseSamoOpozorilo`, `AnsiRendererTests.NajmanjsaDovoljenaVelikost_JeSeSprejemljiva` |

## req-platform (C#/.NET 10 brez težkih odvisnosti)

| AC | Opis | Testi |
|----|------|-------|
| `ac-platform-build` | Build brez opozoril in brez runtime NuGet odvisnosti v Core/Cli | `PlatformTests.KacaCoreInKacaCli_NimataRuntimeOdvisnostiNuGet`; `TreatWarningsAsErrors=true` v `Directory.Build.props` in `dotnet build Kaca.sln` kot kakovostna vrata |
| `ac-platform-core-no-ui` | `Kaca.Core` brez `System.Console`/`DateTime.Now`, samostojna knjižnica | `DomainModelTests.KacaCore_NimaSklicaNaConsoleAliDateTimeNow`, `PlatformTests.KacaCore_JeSamostojnaKnjiznicaBrezProjektnihOdvisnosti` |
| `ac-platform-test` | Vsi testi uspejo brez ročnih korakov in brez interneta | Celotna zbirka `dotnet test Kaca.sln` (vsi testi so lokalni, brez omrežja in pravega terminala) |

## Grafična različica (Kaca.Gui – nadgradnja specifikacije)

Grafična različica (Avalonia UI 11, celozaslonski zaslon, F11) ponja enak pravila, menije,
napredek, shrambo in zaključke kot CLI različica; obstoječa testi ostanejo zeleni.

| Testi | Opis |
|----|------|
| `GameSessionTests` | Hitrost po stopnji (`TickInterval_UstrezaHitrostiStopnje`), premak na hitrosti (`Advance_PoHitrostiStopnje_PremakneKacoZaEnKorak`), zavrnitev 180° obrat (`TryQueueDirection_ZavrneObratInSprejmeNajvecDveSmeri`), pavza (`TogglePause_UstaviCasInObNovitviNadaljuje`), ponovni zagon (`Restart_PoPavzi_VrneIstiZacetek`). |
| `GameControllerTests` | Menigi (glavni, stopnje, skini, ponastavitev, zaključki stopnje in končni zaključek: `GlavniMeni_IgrajZacneNaslednjoStopnjo_BackSeVrneVglavniMeni`, `IzbiraStopnje_ZaklenjenaStopnjaOpozori_KljucOdklenjeneZacne`, `IzbiraSkina_OdklenjenSkinSeIzbrani_ZaklenjenOpozori`, `Ponastavitev_ConfirmPonastaviProfil_BackPreklice`, `ZakljucekStopnje_NaprejZacneNaslednjoStopnjo_EscVRneVMeni`, `KoncniZakljucek_ConfirmDelujeKotBack`), igralni ukazi in pokončno ime (`IgralniUkazi_PavzaInRestartDelujeta`, `IgralniZmagovalniTok_ZAvtomaticnimVodenjem_ShraniNapredekInPrikazeZakljucek`). |

## Posebni kriteriji karte `tkt-test-suite`

| AC | Testi / dokaz |
|----|---------------|
| `ac-tests-traceability` | Ta dokument; vsi zgoraj navedeni testi so v `tests/Kaca.Tests`. |
| `ac-tests-determinism` | `DeterminismTests.Stopnja9_IstiScenarijInSeme_TrijeTekiSoEnaki`, `DeterminismTests.Stopnja9_Scenarij_JeNeodvisenOdSkupnegaStanja`, `DeterminismTests.Stopnja9_RazlicnoSeme_SpremeniPotek`. |
| `ac-tests-journey` | `ProgressionJourneyTests.PotovanjeOdNovegaProfilaDoVsehSkinov_OhraniStanjePoPonovnemZagonu` z `InMemoryProgressStore` in `FakeTimeProvider`. |
| `ac-tests-coverage` | `dotnet test Kaca.sln --collect:"XPlat Code Coverage"` → `Kaca.Core` 90,7 % vrstic (≥ 85 %). |
| `ac-tests-fast` | Celotna zbirka (260 testov) teče ~8 s (< 30 s), brez omrežja. |
| `ac-tests-catalog-guards` | `CatalogGuardTests.KatalogStopenj_MoraImetiNatanko9StopenjVRedu`, `CatalogGuardTests.KatalogSkinov_MoraImetiNatanko10SkinovOdNivoja0Do9` z jasnima sporočiloma. |
