using Barrowmaze.Core.Content;

namespace Barrowmaze.Core.Generation;

/// <summary>User inputs. Everything not set here is decided by the seed.</summary>
public sealed record GenerationSettings
{
    /// <summary>Seed text. Null creates a new random seed.</summary>
    public string? Seed { get; init; }

    /// <summary>Party level band for the whole crypt. Null picks one from the seed.</summary>
    public PartyTier? Tier { get; init; }

    /// <summary>Number of chambers after the entrance, 1 to <see cref="MaxExtraChambers"/>. Null rolls 1–4 from the seed, as in the PDF.</summary>
    public int? ExtraChambers { get; init; }

    public const int MinExtraChambers = 1;
    public const int MaxExtraChambers = 11;

    /// <summary>Throws if a setting is out of range.</summary>
    public void Validate()
    {
        if (ExtraChambers is { } n && (n < MinExtraChambers || n > MaxExtraChambers))
            throw new ArgumentOutOfRangeException(nameof(ExtraChambers), n,
                $"Extra chambers must be {MinExtraChambers} to {MaxExtraChambers} (2 to 12 rooms with the entrance).");
    }
}
