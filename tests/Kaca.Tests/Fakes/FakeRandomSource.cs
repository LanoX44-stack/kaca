using Kaca.Core.Random;

namespace Kaca.Tests.Fakes;

/// <summary>
/// Deterministični lažni vir naključnih števil: vrne zaporedje vnaprej določenih vrednosti
/// in po potrebi ponavlja zadnjo. Uporablja se v testih brez skupnega stanja.
/// </summary>
internal sealed class FakeRandomSource : IRandomSource
{
    private readonly int[] _values;
    private int _index;

    public FakeRandomSource(params int[] values)
    {
        if (values.Length == 0)
        {
            throw new ArgumentException("Vsaj ena vrednost je potrebna.", nameof(values));
        }

        _values = values.ToArray();
    }

    public int CallCount { get; private set; }

    public IReadOnlyList<int> Values => _values;

    public int NextInt(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive)
        {
            throw new ArgumentOutOfRangeException(nameof(maxExclusive), "Zgornja meja mora biti večja od spodnje.");
        }

        CallCount++;
        var value = _values[Math.Min(_index, _values.Length - 1)];
        _index++;
        if (value < minInclusive || value >= maxExclusive)
        {
            throw new InvalidOperationException(
                $"Lažna vrednost {value} je zunaj obsega [{minInclusive}, {maxExclusive}).");
        }

        return value;
    }
}
