namespace Barrowmaze.Core.Randomness;

/// <summary>
/// SplitMix64 generator. Implemented here (instead of System.Random) so a seed gives the
/// same crypt on every .NET version and platform.
/// </summary>
public sealed class SeededRng : IRng
{
    private ulong _state;

    public SeededRng(ulong seed)
    {
        Seed = seed;
        _state = seed;
    }

    public ulong Seed { get; }

    /// <summary>Creates a generator from a seed text, e.g. one typed by the user or read from the URL.</summary>
    public static SeededRng FromText(string seed) => new(StableHash.Of(seed));

    /// <summary>Creates a generator with a fresh random seed.</summary>
    public static SeededRng CreateRandom() => new((ulong)System.Random.Shared.NextInt64());

    public int Next(int maxExclusive)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(maxExclusive, 0);
        // Lemire's multiply-shift reduction: unbiased enough for table picks, no modulo bias on small ranges.
        return (int)(((UInt128)NextUInt64() * (ulong)maxExclusive) >> 64);
    }

    public int Between(int min, int max)
    {
        if (max < min)
            throw new ArgumentException($"max ({max}) must be >= min ({min}).");
        return min + Next(max - min + 1);
    }

    public bool Chance(double probability)
    {
        if (probability is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(probability), "Probability must be between 0 and 1.");
        return NextDouble() < probability;
    }

    public IRng Fork(string key) => new SeededRng(StableHash.Combine(Seed, key));

    private double NextDouble() => (NextUInt64() >> 11) * (1.0 / (1UL << 53));

    private ulong NextUInt64()
    {
        ulong z = _state += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
}
