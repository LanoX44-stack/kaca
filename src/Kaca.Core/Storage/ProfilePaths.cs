namespace Kaca.Core.Storage;

/// <summary>Določi pot do profilne datoteke glede na platformo in morebitni KACA_DATA_DIR.&lt;/summary&gt;
public static class ProfilePaths
{
    public const string DataDirectoryEnvironmentVariable = "KACA_DATA_DIR";
    public const string ProfileFileName = "profile.json";
    public const string LinuxAppDirectory = "kaca";
    public const string DesktopAppDirectory = "Kaca";

    public static string GetDataDirectory() => ResolveDataDirectory(
        Environment.GetEnvironmentVariable,
        OperatingSystem.IsWindows(),
        OperatingSystem.IsMacOS(),
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));

    public static string GetProfilePath() => Path.Combine(GetDataDirectory(), ProfileFileName);

    internal static string ResolveDataDirectory(
        Func<string, string?> getEnvironmentVariable,
        bool isWindows,
        bool isMacOs,
        string homeDirectory,
        string localApplicationData)
    {
        ArgumentNullException.ThrowIfNull(getEnvironmentVariable);

        var overrideDirectory = getEnvironmentVariable(DataDirectoryEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(overrideDirectory))
        {
            return overrideDirectory.Trim();
        }

        if (isWindows)
        {
            var baseDirectory = string.IsNullOrWhiteSpace(localApplicationData)
                ? Path.Combine(homeDirectory, "AppData", "Local")
                : localApplicationData;
            return Path.Combine(baseDirectory, DesktopAppDirectory);
        }

        if (isMacOs)
        {
            return Path.Combine(homeDirectory, "Library", "Application Support", DesktopAppDirectory);
        }

        var xdgDataHome = getEnvironmentVariable("XDG_DATA_HOME");
        var dataHome = !string.IsNullOrWhiteSpace(xdgDataHome)
            ? xdgDataHome
            : Path.Combine(homeDirectory, ".local", "share");
        return Path.Combine(dataHome, LinuxAppDirectory);
    }
}
