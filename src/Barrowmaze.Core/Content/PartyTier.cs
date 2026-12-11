namespace Barrowmaze.Core.Content;

/// <summary>The PDF's three party level columns. One band applies to the whole crypt.</summary>
public enum PartyTier
{
    Tier1,
    Tier2,
    Tier3,
}

public static class LevelBandExtensions
{
    /// <summary>Suffix used in table ids, e.g. "monsters-4-6".</summary>
    public static string Suffix(this PartyTier band) => band switch
    {
        PartyTier.Tier1 => "Tier1",
        PartyTier.Tier2 => "Tier2",
        PartyTier.Tier3 => "Tier3",
        _ => throw new ArgumentOutOfRangeException(nameof(band)),
    };

    public static string Label(this PartyTier band) => band switch
    {
        PartyTier.Tier1 => "Tier 1 (level 1-5)",
        PartyTier.Tier2 => "Tier 2 (level 6-10)",
        PartyTier.Tier3 => "Tier 3 (level 11-15)",
        _ => throw new ArgumentOutOfRangeException(nameof(band)),
    };
}
