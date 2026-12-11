namespace Barrowmaze.Core.Randomness;

/// <summary>FNV-1a 64-bit hash. Unlike string.GetHashCode it is stable across runs.</summary>
internal static class StableHash
{
    private const ulong Offset = 14695981039346656037UL;
    private const ulong Prime = 1099511628211UL;

    public static ulong Of(string text) => Mix(Offset, text);

    public static ulong Combine(ulong seed, string key)
    {
        ulong hash = Offset;
        for (int i = 0; i < 8; i++)
        {
            hash ^= (byte)(seed >> (i * 8));
            hash *= Prime;
        }
        return Mix(hash, key);
    }

    private static ulong Mix(ulong hash, string text)
    {
        foreach (char c in text)
        {
            hash ^= (byte)c;
            hash *= Prime;
            hash ^= (byte)(c >> 8);
            hash *= Prime;
        }
        return hash;
    }
}
