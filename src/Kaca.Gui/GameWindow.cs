using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;

namespace Kaca.Gui;

/// <summary>Glavno okno grafične različice; privzeto celozaslonsko, F11 preklaplja.</summary>
public sealed class GameWindow : Window
{
    private readonly GameSurface _surface;

    public GameWindow(StartupOptions options, GameController controller)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(controller);

        Title = "Kača: Kraljevska pot";
        Background = Ui.Brush("#04070E");
        MinWidth = 800;
        MinHeight = 450;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        using (var iconStream = AssetLoader.Open(new Uri("avares://Kaca.Gui/Assets/icon.png")))
        {
            Icon = new WindowIcon(iconStream);
        }

        _surface = new GameSurface(controller);
        Content = _surface;

        if (options.Windowed)
        {
            Width = 1280;
            Height = 720;
        }
        else
        {
            WindowState = WindowState.FullScreen;
        }

        controller.ExitRequested += OnExitRequested;
        Opened += (_, _) => _surface.Start();
        Closed += (_, _) =>
        {
            _surface.Stop();
            controller.ExitRequested -= OnExitRequested;
        };
    }

    private void OnExitRequested()
    {
        Close();
    }
}
