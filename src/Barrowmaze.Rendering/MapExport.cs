using System.Text;
using Barrowmaze.Core.Content;

namespace Barrowmaze.Rendering;

/// <summary>Sizes and names for exporting a crypt map as an image.</summary>
public static class MapExport
{
    /// <summary>100 pixels per 5 ft grid square; one geometry cell is 10 ft, two squares across.</summary>
    public const int PixelsPerFiveFeet = 100;

    public const int PixelsPerCell = 2 * PixelsPerFiveFeet;

    /// <summary>Image size for the map's bounds (which include the one-cell margin around the crypt).</summary>
    public static (int Width, int Height) PixelSize(Bounds bounds) =>
        ((int)Math.Round(bounds.Width * PixelsPerCell), (int)Math.Round(bounds.Height * PixelsPerCell));

    /// <summary>
    /// "barrowmaze-761624-tier2-5rooms.webp" for the player map, "barrowmaze-761624-tier2-5rooms-gm.webp" for the GM map.
    /// The seed keeps letters, digits and '-'; anything else becomes '_'.
    /// </summary>
    public static string FileName(string seed, PartyTier tier, int rooms, bool gm = false)
    {
        var safe = new StringBuilder();
        foreach (var c in seed.Trim())
            safe.Append(char.IsAsciiLetterOrDigit(c) || c == '-' ? c : '_');
        if (safe.Length == 0) safe.Append("crypt");
        if (safe.Length > 40) safe.Length = 40;
        return $"barrowmaze-{safe}-{tier.Suffix().ToLowerInvariant()}-{rooms}rooms{(gm ? "-gm" : "")}.webp";
    }
}
