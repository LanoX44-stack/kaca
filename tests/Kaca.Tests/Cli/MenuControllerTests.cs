using System.Collections.Immutable;
using Kaca.Cli.App;
using Kaca.Core.Levels;
using Kaca.Core.Progression;
using Kaca.Core.Skins;

namespace Kaca.Tests.Cli;

public sealed class MenuControllerTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void GlavniMeni_ImaSestSlovenskihMoznosti_InZnacnoIzbrano()
    {
        var controller = new MenuController(PlayerProfile.CreateNew(FixedNow));

        var screen = controller.Screen;
        Assert.Equal("Kača: Kraljevska pot", screen.Title);
        Assert.Equal(6, screen.Lines.Count);
        Assert.Equal("> Igraj", screen.Lines[0]);
        Assert.Equal("  Stopnje", screen.Lines[1]);
        Assert.Equal("  Skini", screen.Lines[2]);
        Assert.Equal("  Kako igrati", screen.Lines[3]);
        Assert.Equal("  Ponastavi napredek", screen.Lines[4]);
        Assert.Equal("  Izhod", screen.Lines[5]);
        Assert.Equal(MenuScreenKind.MainMenu, controller.Kind);

        var down = controller.Handle(GameCommand.Down);
        Assert.Equal(MenuAction.None, down.Action);
        Assert.StartsWith(">", controller.Screen.Lines[1]);
        Assert.DoesNotContain(controller.Screen.Lines, line => line == "> Igraj");

        controller.Handle(GameCommand.Up);
        Assert.Equal("> Igraj", controller.Screen.Lines[0]);

        var quit = controller.Handle(GameCommand.Back);
        Assert.Equal(MenuAction.Quit, quit.Action);
    }

    [Fact]
    public void Stopnje_3x3_PrikazeDokoncanoIzbirnoInZaklenjeno()
    {
        var profile = PlayerProfile.CreateNew(FixedNow) with
        {
            CompletedLevels = ImmutableHashSet.Create(1),
            BestScores = ImmutableDictionary<int, int>.Empty.Add(1, 90),
            UnlockedLevels = ImmutableHashSet.Create(1, 2),
        };
        var controller = new MenuController(profile);

        controller.Handle(GameCommand.Down);
        controller.Handle(GameCommand.Confirm);
        Assert.Equal(MenuScreenKind.LevelSelect, controller.Kind);

        var screen = controller.Screen;
        Assert.Equal("Stopnje", screen.Title);
        Assert.Equal(9, screen.Lines.Count);
        Assert.All(screen.Lines, line => Assert.InRange(line.Length, 1, 62));
        var text = string.Join("\n", screen.Lines);
        Assert.Contains("✓", text);
        Assert.Contains("Najbolje: 90", text);
        Assert.Contains("Dokonči stopnjo 2", text);
        Assert.Contains("[Z]", text);

        // Trenutna izbira je stopnja 2 (prva nedokončana odklenjena).
        Assert.Contains("> [ ] 2. stopnja", screen.Lines[0]);

        var start = controller.Handle(GameCommand.Confirm);
        Assert.Equal(MenuAction.StartLevel, start.Action);
        Assert.Equal(2, start.LevelNumber);

        // Pojdi na stopnjo 3 (desno) in poskusi zagnati zaklenjeno stopnjo.
        controller.Handle(GameCommand.Right);
        var blocked = controller.Handle(GameCommand.Confirm);
        Assert.Equal(MenuAction.None, blocked.Action);
        Assert.Null(blocked.LevelNumber);
        Assert.Equal(MenuScreenKind.LevelSelect, controller.Kind);
        Assert.Equal("Dokonči stopnjo 2", controller.Notice);
        Assert.Contains("Dokonči stopnjo 2", controller.Screen.Footer);

        var back = controller.Handle(GameCommand.Back);
        Assert.Equal(MenuAction.None, back.Action);
        Assert.Equal(MenuScreenKind.MainMenu, controller.Kind);
    }

    [Fact]
    public void Skini_PrikazeDesetSkinovSPredoglediInKljucavnicami()
    {
        var profile = PlayerProfile.CreateNew(FixedNow) with
        {
            UnlockedSkins = ImmutableHashSet.Create("skin-zelena", "skin-bakrena"),
        };
        var controller = new MenuController(profile);

        controller.Handle(GameCommand.Down);
        controller.Handle(GameCommand.Down);
        controller.Handle(GameCommand.Confirm);
        Assert.Equal(MenuScreenKind.SkinSelect, controller.Kind);

        var screen = controller.Screen;
        Assert.Equal("Skini", screen.Title);
        Assert.Equal(10, screen.Lines.Count);
        Assert.Contains("Skini", screen.Title);
        Assert.Contains("✓", screen.Lines[0]);
        Assert.Contains("●○○○○○", screen.Lines[0]);
        Assert.Contains("Bakrena", screen.Lines[1]);
        Assert.Contains("◆◇◇◇◇◇", screen.Lines[1]);
        Assert.DoesNotContain("Odkleni", screen.Lines[1]);
        Assert.Contains("⚿", screen.Lines[3]);
        Assert.Contains("Odkleni z dokončanjem stopnje 3", screen.Lines[3]);
        Assert.Contains("★●●●●●", screen.Lines[3]);
        Assert.Contains("Carska", screen.Lines[9]);
        Assert.Contains("✹●●●●●", screen.Lines[9]);
        Assert.Contains("Odkleni z dokončanjem stopnje 9", screen.Lines[9]);
        Assert.All(screen.Lines, line => Assert.InRange(line.Length, 1, 64));

        // Izbira zaklenjenega skina ne spremeni aktivnega.
        controller.Handle(GameCommand.Down);
        controller.Handle(GameCommand.Down);
        var locked = controller.Handle(GameCommand.Confirm);
        Assert.False(locked.ProfileChanged);
        Assert.Equal("skin-zelena", controller.Profile.SelectedSkinId);
        Assert.Contains("Srebrna", controller.Notice);
        Assert.Contains("✓", controller.Screen.Lines[0]);

        // Izbira odklenjenega skina takoj spremeni profil, zahteva shranjevanje in vrne v glavni meni.
        controller.Handle(GameCommand.Up);
        var select = controller.Handle(GameCommand.Confirm);
        Assert.True(select.ProfileChanged);
        Assert.Equal(MenuScreenKind.MainMenu, controller.Kind);
        Assert.Equal("skin-bakrena", controller.Profile.SelectedSkinId);
        Assert.Equal("Izbran skin: Bakrena", controller.Notice);
        Assert.Contains("Izbran skin: Bakrena", controller.Screen.Footer);
        Assert.Equal(profile.UnlockedSkins, controller.Profile.UnlockedSkins);

        controller.Handle(GameCommand.Confirm);
        Assert.Equal(MenuScreenKind.SkinSelect, controller.Kind);
        Assert.Contains("✓", controller.Screen.Lines[1]);
        Assert.DoesNotContain("✓", controller.Screen.Lines[0]);
    }

    [Fact]
    public void AsciiNacin_UporabljaLeAsciiZnakeInPredoglede()
    {
        var profile = PlayerProfile.CreateNew(FixedNow) with
        {
            CompletedLevels = ImmutableHashSet.Create(1),
            BestScores = ImmutableDictionary<int, int>.Empty.Add(1, 90),
            UnlockedLevels = ImmutableHashSet.Create(1, 2),
        };
        var controller = new MenuController(profile, asciiMode: true);

        Assert.Equal("Kaca: Kraljevska pot", controller.Screen.Title);
        Assert.All(controller.Screen.Lines, line => Assert.True(line.All(ch => ch < 128), line));

        controller.Handle(GameCommand.Down);
        controller.Handle(GameCommand.Confirm);
        var levels = controller.Screen;
        Assert.All(levels.Lines, line => Assert.True(line.All(ch => ch < 128), line));
        Assert.Contains("v", string.Join("\n", levels.Lines));
        Assert.Contains("[x]", string.Join("\n", levels.Lines));
        Assert.Contains("Dokonci stopnjo 2", string.Join("\n", levels.Lines));

        controller.Handle(GameCommand.Back);
        controller.Handle(GameCommand.Down);
        controller.Handle(GameCommand.Confirm);
        var skins = controller.Screen;
        Assert.Equal("Skini", skins.Title);
        Assert.All(skins.Lines, line => Assert.True(line.All(ch => ch < 128), line));
        Assert.All(skins.Lines, line => Assert.Contains("@ooooo", line));
        Assert.Contains("x", skins.Lines[2]);
        Assert.Contains("Odkleni z dokoncanjem stopnje 2", skins.Lines[2]);
    }

    [Fact]
    public void KakoIgrati_InPonastavitev_PrekliceInPotrdi()
    {
        var profile = PlayerProfile.CreateNew(FixedNow) with
        {
            CompletedLevels = ImmutableHashSet.Create(1, 2),
            BestScores = ImmutableDictionary<int, int>.Empty.Add(1, 50).Add(2, 80),
            UnlockedLevels = ImmutableHashSet.Create(1, 2, 3),
            UnlockedSkins = ImmutableHashSet.Create("skin-zelena", "skin-bakrena"),
            SelectedSkinId = "skin-bakrena",
        };
        var controller = new MenuController(profile, timeProvider: new Kaca.Tests.Fakes.FakeTimeProvider(FixedNow));

        controller.Handle(GameCommand.Down);
        controller.Handle(GameCommand.Down);
        controller.Handle(GameCommand.Down);
        controller.Handle(GameCommand.Confirm);
        Assert.Equal(MenuScreenKind.HowToPlay, controller.Kind);
        var howTo = controller.Screen;
        Assert.Equal("Kako igrati", howTo.Title);
        var howToText = string.Join("\n", howTo.Lines);
        Assert.Contains("P", howToText);
        Assert.Contains("R", howToText);
        Assert.Contains("Esc", howToText);
        Assert.Contains("jabolka", howToText);

        controller.Handle(GameCommand.Back);
        Assert.Equal(MenuScreenKind.MainMenu, controller.Kind);

        controller.Handle(GameCommand.Down);
        controller.Handle(GameCommand.Confirm);
        Assert.Equal(MenuScreenKind.ConfirmReset, controller.Kind);
        Assert.Contains("ponastaviti", string.Join("\n", controller.Screen.Lines));

        var cancelled = controller.Handle(GameCommand.Back);
        Assert.False(cancelled.ProfileChanged);
        Assert.Equal(MenuScreenKind.MainMenu, controller.Kind);
        Assert.Equal(profile.CompletedLevels, controller.Profile.CompletedLevels);
        Assert.Equal(profile.SelectedSkinId, controller.Profile.SelectedSkinId);

        controller.Handle(GameCommand.Confirm);
        var confirmed = controller.Handle(GameCommand.Confirm);
        Assert.True(confirmed.ProfileChanged);
        Assert.Equal(MenuScreenKind.MainMenu, controller.Kind);
        Assert.Empty(controller.Profile.CompletedLevels);
        Assert.Empty(controller.Profile.BestScores);
        Assert.Equal(ImmutableHashSet.Create(1), controller.Profile.UnlockedLevels);
        Assert.Equal(ImmutableHashSet.Create("skin-zelena"), controller.Profile.UnlockedSkins);
        Assert.Equal("skin-zelena", controller.Profile.SelectedSkinId);
        Assert.Equal("Napredek je ponastavljen.", controller.Notice);
    }

    [Fact]
    public void ZakljucekStopnje_PrvicPrikazeOdklenjenoInPonovnoBrez()
    {
        var profile = PlayerProfile.CreateNew(FixedNow);
        var time = new Kaca.Tests.Fakes.FakeTimeProvider(FixedNow);
        foreach (var level in new[] { 1, 2 })
        {
            profile = ProgressionService.ApplyLevelCompleted(profile, level, 50 + level * 10, time).Profile;
        }

        var firstResult = ProgressionService.ApplyLevelCompleted(profile, 3, 120, time);
        var controller = new MenuController(firstResult.Profile, timeProvider: time);
        controller.ShowLevelCompletion(3, 120, firstResult);

        Assert.Equal(MenuScreenKind.LevelComplete, controller.Kind);
        var screen = controller.Screen;
        Assert.Equal("Stopnja 3 dokončana", screen.Title);
        var text = string.Join("\n", screen.Lines);
        Assert.Contains("Rezultat: 120", text);
        Assert.Contains("Novi najboljši rezultat: 120", text);
        Assert.Contains("Odklenjeno: Zlata", text);
        Assert.Contains("★●●●●●", text);
        Assert.Contains("Naprej: Enter", text);
        Assert.Contains("R", text);
        Assert.Contains("Esc", text);

        var next = controller.Handle(GameCommand.Confirm);
        Assert.Equal(MenuAction.StartLevel, next.Action);
        Assert.Equal(4, next.LevelNumber);

        var restart = controller.Handle(GameCommand.Restart);
        Assert.Equal(MenuAction.StartLevel, restart.Action);
        Assert.Equal(3, restart.LevelNumber);

        controller.Handle(GameCommand.Back);
        Assert.Equal(MenuScreenKind.MainMenu, controller.Kind);

        // Ponovna igra z nižjim rezultatom ne razkrije skina znova in ne posodobi najboljšega.
        var replayResult = ProgressionService.ApplyLevelCompleted(firstResult.Profile, 3, 90, time);
        Assert.False(replayResult.FirstCompletion);
        Assert.False(replayResult.NewBestScore);
        controller.ShowLevelCompletion(3, 90, replayResult);
        var replayText = string.Join("\n", controller.Screen.Lines);
        Assert.DoesNotContain("Odklenjeno:", replayText);
        Assert.Contains("Najboljši rezultat: 120", replayText);

        // Višji rezultat posodobi najboljši rezultat brez ponovnega odklepa.
        var betterResult = ProgressionService.ApplyLevelCompleted(replayResult.Profile, 3, 150, time);
        Assert.True(betterResult.NewBestScore);
        controller.ShowLevelCompletion(3, 150, betterResult);
        var betterText = string.Join("\n", controller.Screen.Lines);
        Assert.DoesNotContain("Odklenjeno:", betterText);
        Assert.Contains("Novi najboljši rezultat: 150", betterText);
    }

    [Fact]
    public void FinalniZakljucek_PrvicSamoEnkrat()
    {
        var profile = PlayerProfile.CreateNew(FixedNow);
        var time = new Kaca.Tests.Fakes.FakeTimeProvider(FixedNow);
        for (var level = 1; level <= 8; level++)
        {
            profile = ProgressionService.ApplyLevelCompleted(profile, level, 100 * level, time).Profile;
        }

        var firstResult = ProgressionService.ApplyLevelCompleted(profile, 9, 900, time);
        var controller = new MenuController(firstResult.Profile, timeProvider: time);
        controller.ShowLevelCompletion(9, 900, firstResult);

        Assert.Equal(MenuScreenKind.FinalEnding, controller.Kind);
        var screen = controller.Screen;
        Assert.Equal("Čestitke, Carska kača!", screen.Title);
        var text = string.Join("\n", screen.Lines);
        Assert.Contains("9 stopenj", text);
        Assert.Contains("vsi skini", text);
        Assert.Contains("✹●●●●●", text);
        Assert.Contains("Esc", text);

        // Enter na zaključnem zaslonu ne naredi nič; Esc vrne v glavni meni.
        Assert.Equal(MenuAction.None, controller.Handle(GameCommand.Confirm).Action);
        Assert.Equal(MenuScreenKind.FinalEnding, controller.Kind);
        controller.Handle(GameCommand.Back);
        Assert.Equal(MenuScreenKind.MainMenu, controller.Kind);

        // Ponovna zmaga na stopnji 9 ni več prvi zaključek.
        var replayResult = ProgressionService.ApplyLevelCompleted(firstResult.Profile, 9, 500, time);
        Assert.False(replayResult.FirstCompletion);
        controller.ShowLevelCompletion(9, 500, replayResult);
        Assert.Equal(MenuScreenKind.LevelComplete, controller.Kind);
        Assert.Equal("Stopnja 9 dokončana", controller.Screen.Title);
        Assert.DoesNotContain("Čestitke", controller.Screen.Title);
        var replayText = string.Join("\n", controller.Screen.Lines);
        Assert.DoesNotContain("Odklenjeno:", replayText);
        Assert.Contains("Ponovni zagon: R", replayText);
        Assert.Equal(MenuAction.None, controller.Handle(GameCommand.Confirm).Action);
    }

    [Fact]
    public void PokvarjenProfil_OpzoriloJeVNogiGlavnegaMenija()
    {
        var controller = new MenuController(PlayerProfile.CreateNew(FixedNow));
        controller.SetCorruptionNotice("/tmp/kaca/profile.corrupt-20261229T120000Z.json");

        var screen = controller.Screen;
        Assert.NotNull(screen.Footer);
        Assert.Contains(MenuController.CorruptProfileNotice, screen.Footer);
        Assert.Contains("profile.corrupt-20261229T120000Z.json", screen.Footer);
        Assert.Equal("Prejšnji napredek je bil poškodovan; ustvarjen je nov profil.", MenuController.CorruptProfileNotice);
    }
}
