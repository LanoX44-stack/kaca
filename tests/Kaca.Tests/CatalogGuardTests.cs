using Kaca.Core.Levels;
using Kaca.Core.Skins;

namespace Kaca.Tests;

public sealed class CatalogGuardTests
{
    [Fact]
    public void KatalogStopenj_MoraImetiNatanko9StopenjVRedu()
    {
        Assert.True(
            LevelCatalog.All.Length == 9,
            "Katalog stopenj mora vsebovati natanko 9 stopenj (1–9); trenutno jih je "
            + $"{LevelCatalog.All.Length}. Preveri LevelCatalog.All.");
        Assert.True(
            LevelCatalog.All.Select(level => level.Number).SequenceEqual(Enumerable.Range(1, 9)),
            "Stopnje v katalogu morajo biti natanko v vrstnem redu 1–9.");

        for (var index = 0; index < LevelCatalog.All.Length; index++)
        {
            Assert.True(
                LevelCatalog.All[index].Number == index + 1,
                $"Stopnja na mestu {index} mora imeti številko {index + 1}.");
        }
    }

    [Fact]
    public void KatalogSkinov_MoraImetiNatanko10SkinovOdNivoja0Do9()
    {
        Assert.True(
            SkinCatalog.All.Length == 10,
            "Katalog skinov mora vsebovati natanko 10 skinov (nivoji 0–9); trenutno jih je "
            + $"{SkinCatalog.All.Length}. Preveri SkinCatalog.All.");
        Assert.True(
            SkinCatalog.All.Select(skin => skin.Tier).SequenceEqual(Enumerable.Range(0, 10)),
            "Skini v katalogu morajo biti natanko po nivojih 0–9 v tem vrstnem redu.");

        for (var index = 0; index < SkinCatalog.All.Length; index++)
        {
            Assert.True(
                SkinCatalog.All[index].Tier == index,
                $"Skin na mestu {index} mora imeti nivo {index}.");
        }
    }
}
