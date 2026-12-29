namespace Kaca.Core.Random;

/// <summary>Deterministični vir naključnih števil, ki ga je mogoče zamenjati v testih.</summary>
public interface IRandomSource
{
    /// <summary>Vrne naključno celo število v obsegu [minInclusive, maxExclusive).</summary>
    int NextInt(int minInclusive, int maxExclusive);
}
