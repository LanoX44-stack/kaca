using Avalonia;
using Avalonia.Media;

namespace Kaca.Gui;

/// <summary>Vstopna točka grafične različice igre Kača: Kraljevska pot.</summary>
internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        StartupOptions.Current = StartupOptions.Parse(args);
        if (StartupOptions.Current.ShowHelp)
        {
            Console.WriteLine(StartupOptions.Usage);
            return;
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .With(new FontManagerOptions
            {
                DefaultFamilyName = "avares://Kaca.Gui/Assets/Fonts#Noto Sans",
            })
            .LogToTrace();
    }
}
