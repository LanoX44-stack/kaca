using Kaca.Cli.App;
using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Skins;
using Kaca.Gui;

namespace Kaca.Tests.Gui;

public sealed class GameControllerTests
{
    private static async Task<GameController> CreateDemoAsync(string demo, int seed = 12345)
    {
        var controller = new GameController(seed, demo: true);
        await controller.InitializeAsync(demo);
        return controller;
    }

    [Fact]
    public async Task GlavniMeni_IgrajZacneNaslednjoStopnjo_BackSeVrneVglavniMeni()
    {
        var controller = await CreateDemoAsync("main");
        Assert.Equal(MenuScreenKind.MainMenu, controller.Menu.Kind);
        Assert.False(controller.InGame);

        controller.HandleMenuCommand(GameCommand.Confirm);
        Assert.True(controller.InGame);
        Assert.Equal(5, controller.Session!.Snapshot.LevelNumber);

        controller.HandleGameCommand(GameCommand.Back);
        Assert.False(controller.InGame);
        Assert.Equal(MenuScreenKind.MainMenu, controller.Menu.Kind);
    }

    [Fact]
    public async Task IzbiraStopnje_ZaklenjenaStopnjaOpozori_KljucOdklenjeneZacne()
    {
        var controller = await CreateDemoAsync("levels");
        Assert.Equal(MenuScreenKind.LevelSelect, controller.Menu.Kind);
        Assert.Equal(4, controller.Menu.LevelIndex);

        controller.SelectLevel(8);
        controller.HandleMenuCommand(GameCommand.Confirm);
        Assert.False(controller.InGame);
        Assert.Contains("Dokonči stopnjo 8", controller.Menu.Notice);

        controller.SelectLevel(4);
        controller.HandleMenuCommand(GameCommand.Confirm);
        Assert.True(controller.InGame);
        Assert.Equal(5, controller.Session!.Snapshot.LevelNumber);
    }

    [Fact]
    public async Task IzbiraSkina_OdklenjenSkinSeIzbrani_ZaklenjenOpozori()
    {
        var controller = await CreateDemoAsync("skins");
        Assert.Equal(MenuScreenKind.SkinSelect, controller.Menu.Kind);

        controller.SelectSkin(9);
        controller.HandleMenuCommand(GameCommand.Confirm);
        Assert.Equal(MenuScreenKind.SkinSelect, controller.Menu.Kind);
        Assert.Contains("zaklenjen", controller.Menu.Notice!, StringComparison.OrdinalIgnoreCase);

        controller.SelectSkin(3);
        controller.HandleMenuCommand(GameCommand.Confirm);
        Assert.Equal(MenuScreenKind.MainMenu, controller.Menu.Kind);
        Assert.Equal(SkinCatalog.All[3].Id, controller.Menu.Profile.SelectedSkinId);
    }

    [Fact]
    public async Task Ponastavitev_ConfirmPonastaviProfil_BackPreklice()
    {
        var controller = await CreateDemoAsync("reset");
        Assert.Equal(MenuScreenKind.ConfirmReset, controller.Menu.Kind);

        controller.HandleMenuCommand(GameCommand.Back);
        Assert.Equal(MenuScreenKind.MainMenu, controller.Menu.Kind);
        Assert.NotEmpty(controller.Menu.Profile.CompletedLevels);

        controller.SelectMainMenu(4);
        controller.HandleMenuCommand(GameCommand.Confirm);
        Assert.Equal(MenuScreenKind.ConfirmReset, controller.Menu.Kind);
        controller.HandleMenuCommand(GameCommand.Confirm);
        Assert.Equal(MenuScreenKind.MainMenu, controller.Menu.Kind);
        Assert.Empty(controller.Menu.Profile.CompletedLevels);
        Assert.Equal("Napredek je ponastavljen.", controller.Menu.Notice);
    }

    [Fact]
    public async Task ZakljucekStopnje_NaprejZacneNaslednjoStopnjo_EscVRneVMeni()
    {
        var controller = await CreateDemoAsync("complete:3");
        Assert.Equal(MenuScreenKind.LevelComplete, controller.Menu.Kind);
        Assert.Equal(3, controller.Menu.CompletionLevel);
        Assert.True(controller.Menu.CompletionScore > 0);

        controller.HandleMenuCommand(GameCommand.Confirm);
        Assert.True(controller.InGame);
        Assert.Equal(4, controller.Session!.Snapshot.LevelNumber);

        controller.HandleGameCommand(GameCommand.Back);
        Assert.False(controller.InGame);
        Assert.Equal(MenuScreenKind.MainMenu, controller.Menu.Kind);
        controller.HandleMenuCommand(GameCommand.Confirm);
        Assert.True(controller.InGame);
        Assert.Equal(4, controller.Session!.Snapshot.LevelNumber);
        controller.HandleGameCommand(GameCommand.Back);

        // R na zaslonu zaključka ponovno začne isto stopnjo.
        var second = await CreateDemoAsync("complete:3");
        second.HandleMenuCommand(GameCommand.Restart);
        Assert.True(second.InGame);
        Assert.Equal(3, second.Session!.Snapshot.LevelNumber);
    }

    [Fact]
    public async Task KoncniZakljucek_ConfirmDelujeKotBack()
    {
        var controller = await CreateDemoAsync("final");
        Assert.Equal(MenuScreenKind.FinalEnding, controller.Menu.Kind);

        controller.HandleMenuCommand(GameCommand.Confirm);
        Assert.Equal(MenuScreenKind.MainMenu, controller.Menu.Kind);
    }

    [Fact]
    public async Task IgralniUkazi_PavzaInRestartDelujeta()
    {
        var controller = await CreateDemoAsync("game:1");
        var session = controller.Session!;
        Assert.Equal(0, session.Snapshot.Tick);

        controller.HandleGameCommand(GameCommand.Pause);
        Assert.True(session.Paused);

        controller.HandleGameCommand(GameCommand.Restart);
        Assert.False(session.Paused);
        Assert.Equal(0, session.Snapshot.Tick);

        controller.HandleGameCommand(GameCommand.Up);
        controller.HandleGameCommand(GameCommand.Up);
        controller.Tick(0.25);
        Assert.Equal(1, session.Snapshot.Tick);
    }

    [Fact]
    public async Task IgralniZmagovalniTok_ZAvtomaticnimVodenjem_ShraniNapredekInPrikazeZakljucek()
    {
        // Deterministni seed: požreški igralec (BFS po torusu) poje vsa jabolka 1. stopnje.
        var controller = await CreateDemoAsync("game:1", seed: 12345);
        var session = controller.Session!;
        Assert.Equal(1, session.Snapshot.LevelNumber);

        for (var tick = 0; tick < 600 && controller.InGame; tick++)
        {
            var snapshot = session.Snapshot;
            if (snapshot.Phase != GamePhase.Playing)
            {
                break;
            }

            var next = NextDirection(snapshot);
            if (next is { } direction)
            {
                controller.HandleGameCommand(ToCommand(direction));
            }

            controller.Tick(session.TickInterval);
        }

        Assert.False(controller.InGame);
        Assert.Equal(MenuScreenKind.LevelComplete, controller.Menu.Kind);
        Assert.Equal(1, controller.Menu.CompletionLevel);
        Assert.True(controller.Menu.CompletionScore > 0);
        Assert.Contains(1, controller.Menu.Profile.CompletedLevels);
        Assert.Contains(2, controller.Menu.Profile.UnlockedLevels);
        Assert.Contains(SkinCatalog.All[1].Id, controller.Menu.Profile.UnlockedSkins);
        Assert.True(controller.Menu.CompletionFirst);
    }

    private static GameCommand ToCommand(Direction direction)
    {
        return direction switch
        {
            Direction.Up => GameCommand.Up,
            Direction.Right => GameCommand.Right,
            Direction.Down => GameCommand.Down,
            _ => GameCommand.Left,
        };
    }

    /// <summary>BFS do jabolka po torusu (stopnja 1 ima prehodne robove in ni skal).</summary>
    private static Direction? NextDirection(GameSnapshot snapshot)
    {
        if (snapshot.Apple is not { } apple || snapshot.Snake.IsDefaultOrEmpty)
        {
            return null;
        }

        var width = snapshot.Definition.Width;
        var height = snapshot.Definition.Height;
        var head = snapshot.Head;
        var blocked = snapshot.Snake.Skip(1).ToHashSet();

        var queue = new Queue<(Position Cell, Direction First)>();
        var seen = new HashSet<Position> { head };
        foreach (var direction in new[] { Direction.Up, Direction.Right, Direction.Down, Direction.Left })
        {
            var (dx, dy) = direction.Vector();
            var next = new Position((head.X + dx + width) % width, (head.Y + dy + height) % height);
            if (blocked.Contains(next) || !seen.Add(next))
            {
                continue;
            }

            if (next == apple)
            {
                return direction;
            }

            queue.Enqueue((next, direction));
        }

        while (queue.Count > 0)
        {
            var (cell, first) = queue.Dequeue();
            foreach (var direction in new[] { Direction.Up, Direction.Right, Direction.Down, Direction.Left })
            {
                var (dx, dy) = direction.Vector();
                var next = new Position((cell.X + dx + width) % width, (cell.Y + dy + height) % height);
                if (blocked.Contains(next) || !seen.Add(next))
                {
                    continue;
                }

                if (next == apple)
                {
                    return first;
                }

                queue.Enqueue((next, first));
            }
        }

        return null;
    }
}
