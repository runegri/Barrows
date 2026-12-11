using Barrowmaze.Core.Content;
using Microsoft.AspNetCore.WebUtilities;

namespace Barrowmaze.Core.Generation;

/// <summary>
/// The crypt settings that live in the page URL: <c>?seed=761624&amp;level=Tier1&amp;rooms=8</c>.
/// Level values are the band suffixes 1-3, 4-6 and 7-10; rooms is the total including the entrance, 2 to 12.
/// A missing or unknown value means random.
/// </summary>
public sealed record CryptQuery(string? Seed, PartyTier? Tier, int? Rooms = null)
{
    public const string SeedKey = "seed";
    public const string TierKey = "tier";
    public const string RoomsKey = "rooms";
    public const int MinRooms = GenerationSettings.MinExtraChambers + 1;
    public const int MaxRooms = GenerationSettings.MaxExtraChambers + 1;

    /// <summary>Reads a query string, with or without the leading '?'. Unknown keys are ignored.</summary>
    public static CryptQuery Parse(string? queryString)
    {
        var query = QueryHelpers.ParseQuery(queryString);

        string? seed = null;
        PartyTier? tier = null;
        int? rooms = null;

        if (query.TryGetValue(SeedKey, out var seedValue))
        {
            seed = ParseSeed(seedValue.First());
        }

        if (query.TryGetValue(TierKey, out var levelValue))
        {
            tier = ParseLevel(levelValue.First());
        }

        if (query.TryGetValue(RoomsKey, out var roomsValue))
        {
            rooms = ParseRooms(roomsValue.First());
        }
        
        return new CryptQuery(seed, tier, rooms);
    }

    private static string? ParseSeed(string? seed)
    {
        if (string.IsNullOrWhiteSpace(seed))
        {
            return null;
        }

        return seed.Trim();
    }

    /// <summary>"1-3", "4-6" or "7-10" to a band; anything else gives null (random).</summary>
    public static PartyTier? ParseLevel(string? text) =>
        Enum.GetValues<PartyTier>().Cast<PartyTier?>().FirstOrDefault(b => b!.Value.Suffix() == text?.Trim());

    /// <summary>A whole number from 2 to 12; anything else gives null (random).</summary>
    public static int? ParseRooms(string? text) =>
        int.TryParse(text?.Trim(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var n)
        && n >= MinRooms && n <= MaxRooms ? n : null;

    /// <summary>The query string, starting with '?', or "" when there is nothing to store.</summary>
    public string ToQueryString()
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(Seed)) parts.Add($"{SeedKey}={Uri.EscapeDataString(Seed.Trim())}");
        if (Tier is { } level) parts.Add($"{TierKey}={level.Suffix()}");
        if (Rooms is { } rooms) parts.Add($"{RoomsKey}={rooms}");
        return parts.Count == 0 ? "" : "?" + string.Join("&", parts);
    }

    public GenerationSettings ToSettings() => new() { Seed = Seed, Tier = Tier, ExtraChambers = Rooms - 1 };
}
