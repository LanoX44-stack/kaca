using System.Xml.Linq;

namespace Kaca.Tests;

public sealed class PlatformTests
{
    [Fact]
    public void KacaCoreInKacaCli_NimataRuntimeOdvisnostiNuGet()
    {
        var root = FindRepositoryRoot();
        foreach (var project in new[] { "Kaca.Core", "Kaca.Cli" })
        {
            var path = Path.Combine(root, "src", project, $"{project}.csproj");
            var document = XDocument.Load(path);
            var references = document
                .Descendants("PackageReference")
                .Select(element => (string?)element.Attribute("Include"))
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .ToList();

            Assert.True(
                references.Count == 0,
                $"{project} ne sme imeti runtime odvisnosti NuGet; najdene: {string.Join(", ", references)}.");
        }
    }

    [Fact]
    public void KacaCore_JeSamostojnaKnjiznicaBrezProjektnihOdvisnosti()
    {
        var root = FindRepositoryRoot();
        var document = XDocument.Load(Path.Combine(root, "src", "Kaca.Core", "Kaca.Core.csproj"));
        Assert.Empty(document.Descendants("ProjectReference"));
        Assert.Empty(document.Descendants("PackageReference"));
        Assert.Empty(document.Descendants("OutputType"));
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Kaca.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Korena repozitorija (Kaca.sln) ni bilo mogoče najti.");
    }
}
