namespace Barrowmaze.Core.Randomness;

/// <summary>Deterministic random source. The same seed always gives the same sequence.</summary>
public interface IRng
{
    /// <summary>The seed this generator was created from.</summary>
    ulong Seed { get; }

    /// <summary>Returns an integer in [0, maxExclusive).</summary>
    int Next(int maxExclusive);

    /// <summary>Returns an integer in [min, max], both inclusive.</summary>
    int Between(int min, int max);

    /// <summary>Returns true with probability <paramref name="probability"/> (0..1).</summary>
    bool Chance(double probability);

    /// <summary>
    /// Creates an independent generator derived from this seed and a key, e.g. "chamber-3/trap".
    /// Used to reroll one part of a crypt without changing the rest.
    /// </summary>
    IRng Fork(string key);
}
