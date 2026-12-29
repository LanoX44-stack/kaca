using System.Collections.Immutable;
using Kaca.Tests.Fakes;
using Kaca.Core.Common;
using Kaca.Core.Game;
using Kaca.Core.Levels;
using Kaca.Core.Progression;
using Kaca.Core.Random;

namespace Kaca.Tests;

public sealed class DomainModelTests
{
    [Fact]
    public void Position_Enakost_Hash_InPrevajanje()
    {
        var a = new Position(3, 4);
        var b = new Position(3, 4);
        var different = new Position(4, 3);

        Assert.Equal(a, b);
        Assert.True(a == b);
        Assert.NotEqual(a, different);

        var dictionary = new Dictionary<Position, int> { [a] = 7 };
        Assert.True(dictionary.TryGetValue(b, out var value));
        Assert.Equal(7, value);

        Assert.Equal(new Position(4, 4), a.Translate(Direction.Right));
        Assert.Equal(new Position(3, 3), a.Translate(Direction.Up));
        Assert.Equal(10, a.ManhattanDistance(new Position(8, 9)));
    }

    [Fact]
    public void Position_Sosedi_VNormativnemVrstnemRedu()
    {
        var neighbors = new Position(5, 5).Neighbors();

        Assert.Equal(
            new[]
            {
                new Position(5, 4),
                new Position(6, 5),
                new Position(5, 6),
                new Position(4, 5),
            },
            neighbors.ToArray());
    }

    [Fact]
    public void Direction_Vektorji_NasprotnaSmer_InZavoj()
    {
        Assert.Equal((1, 0), Direction.Right.Vector());
        Assert.Equal((-1, 0), Direction.Right.Opposite().Vector());
        Assert.Equal(Direction.Left, Direction.Right.Opposite());
        Assert.True(Direction.Right.WouldReverse(Direction.Left));
        Assert.False(Direction.Right.WouldReverse(Direction.Up));
        Assert.True(DirectionRules.TryFromVector(0, -1, out var up));
        Assert.Equal(Direction.Up, up);
        Assert.False(DirectionRules.TryFromVector(2, 0, out _));
    }

    [Fact]
    public void SeededRandomSource_JeDeterministicen()
    {
        var first = new SeededRandomSource(12345);
        var second = new SeededRandomSource(12345);
        var third = new SeededRandomSource(54321);

        var firstSequence = Enumerable.Range(0, 10).Select(_ => first.NextInt(0, 10)).ToArray();
        var secondSequence = Enumerable.Range(0, 10).Select(_ => second.NextInt(0, 10)).ToArray();
        var thirdSequence = Enumerable.Range(0, 10).Select(_ => third.NextInt(0, 10)).ToArray();

        Assert.Equal(firstSequence, secondSequence);
        Assert.NotEqual(firstSequence, thirdSequence);
    }

    [Fact]
    public void SeededRandomSource_ZavrneNeveljavenObseg()
    {
        var random = new SeededRandomSource(1);
        Assert.Throws<ArgumentOutOfRangeException>(() => random.NextInt(5, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => random.NextInt(6, 5));
    }

    [Fact]
    public void PlayerProfile_NovProfil_ImaPrivzeteVrednosti()
    {
        var profile = new PlayerProfile();

        Assert.Equal(1, profile.SchemaVersion);
        Assert.Empty(profile.CompletedLevels);
        Assert.Empty(profile.BestScores);
        Assert.Equal([1], profile.UnlockedLevels);
        Assert.Equal(["skin-zelena"], profile.UnlockedSkins);
        Assert.Equal("skin-zelena", profile.SelectedSkinId);
        Assert.Equal(default, profile.UpdatedAtUtc);
    }

    [Fact]
    public void PlayerProfile_Enakost_JeVsebinska()
    {
        var first = new PlayerProfile
        {
            CompletedLevels = ImmutableHashSet.Create(1, 2),
            BestScores = ImmutableDictionary<int, int>.Empty.Add(1, 80).Add(2, 120),
            UpdatedAtUtc = new DateTimeOffset(2026, 12, 29, 12, 0, 0, TimeSpan.Zero),
        };
        var second = first with
        {
            CompletedLevels = ImmutableHashSet.Create(2, 1),
            BestScores = ImmutableDictionary<int, int>.Empty.Add(2, 120).Add(1, 80),
        };

        Assert.Equal(first, second);
    }

    [Fact]
    public void GameInput_InDogodki_OsnovneLastnosti()
    {
        var none = GameInput.None;
        Assert.Null(none.Turn);
        Assert.False(none.Pause);
        Assert.False(none.Restart);
        Assert.False(none.Quit);

        GameInput input = GameInput.TurnTo(Direction.Up);
        Assert.Equal(Direction.Up, input.Turn);

        GameEvent eaten = new AppleEaten(new Position(1, 2), 3, 50);
        GameEvent died = new SnakeDied(DeathCause.Wall, new Position(0, 0));
        GameEvent completed = new LevelCompleted(1, 100, 50);
        GameEvent spawned = new FoodSpawned(new Position(4, 4));
        GameEvent warning = new HazardWarning(3);

        Assert.IsType<AppleEaten>(eaten);
        Assert.IsType<SnakeDied>(died);
        Assert.IsType<LevelCompleted>(completed);
        Assert.IsType<FoodSpawned>(spawned);
        Assert.IsType<HazardWarning>(warning);
    }

    [Fact]
    public void Result_Tipi_VrnejorazlicneRezultate()
    {
        var ok = Result.Ok();
        var fail = Result.Fail("napaka");
        Assert.True(ok.IsSuccess);
        Assert.True(fail.IsFailure);
        Assert.Equal("napaka", fail.Error);

        var withValue = Result<int>.Ok(5);
        Assert.Equal(5, withValue.Value);
        var failedValue = Result<int>.Fail("ni");
        Assert.True(failedValue.IsFailure);
        Assert.Equal("ni", failedValue.Error);

        var typed = Result<int, string>.Ok(9);
        Assert.Equal(9, typed.Value);
        var typedError = Result<int, string>.Fail("zavrnjeno");
        Assert.Equal("zavrnjeno", typedError.Error);
    }

    [Fact]
    public void KacaCore_NimaSklicaNaConsoleAliDateTimeNow()
    {
        var root = FindRepositoryRoot();
        var sourceFiles = Directory.GetFiles(
            Path.Combine(root, "src", "Kaca.Core"),
            "*.cs",
            SearchOption.AllDirectories);

        Assert.NotEmpty(sourceFiles);

        foreach (var file in sourceFiles)
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                || file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            {
                continue;
            }

            var text = File.ReadAllText(file);
            Assert.DoesNotContain("System.Console", text, StringComparison.Ordinal);
            Assert.DoesNotContain("Console.", text, StringComparison.Ordinal);
            Assert.DoesNotContain("DateTime.Now", text, StringComparison.Ordinal);
            Assert.DoesNotContain("DateTime.UtcNow", text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void FakeRandomSource_VrtaZaporedjaInPreverjaMejo()
    {
        var fake = new FakeRandomSource(5, 0);
        Assert.Equal(5, fake.NextInt(0, 10));
        Assert.Equal(0, fake.NextInt(0, 1));
        Assert.Equal(2, fake.CallCount);
        // Po zapadnjem vrednosti se ponavlja.
        Assert.Equal(0, fake.NextInt(0, 1));
        Assert.Equal(3, fake.CallCount);
        Assert.Throws<ArgumentOutOfRangeException>(() => fake.NextInt(5, 5));
        Assert.Throws<InvalidOperationException>(() => new FakeRandomSource(99).NextInt(0, 10));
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
