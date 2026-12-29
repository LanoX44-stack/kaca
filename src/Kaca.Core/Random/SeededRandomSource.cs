namespace Kaca.Core.Random;

/// <summary>Naključni vir, ki uporablja standardni <see cref="System.Random"/> s semenom.</summary>
public sealed class SeededRandomSource : IRandomSource
{
    private readonly System.Random _random;

    public SeededRandomSource(int seed)
    {
        Seed = seed;
        _random = new System.Random(seed);
    }

    public int Seed { get; }

    public int NextInt(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive)
        {
            throw new ArgumentOutOfRangeException(nameof(maxExclusive), "Zgornja meja mora biti večja od spodnje.");
        }

        return _random.Next(minInclusive, maxExclusive);
    }
}
