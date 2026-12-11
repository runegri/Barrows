using Barrowmaze.Core.Content;

namespace Barrowmaze.Rendering.Tests;

public class MapExportTests
{
    [Fact]
    public void One_cell_is_two_5_ft_squares_of_100_px()
    {
        Assert.Equal(200, MapExport.PixelsPerCell);
        Assert.Equal((200, 400), MapExport.PixelSize(new Bounds(-3, 5, 1, 2)));
        Assert.Equal((8800, 8400), MapExport.PixelSize(new Bounds(0, 0, 44, 42)));
    }

    [Fact]
    public void Pixel_size_covers_the_map_bounds_including_the_margin()
    {
        var map = CryptMapBuilder.Build(Core.Layout.LayoutEngine.Layout(
            [(1, Core.Geomorphs.Geomorph.Parse("e", "e", Core.Geomorphs.GeomorphKind.Entrance, "###\n###\n.S."))],
            new Core.Randomness.SeededRng(1)));
        var (w, h) = MapExport.PixelSize(map.Bounds);
        Assert.Equal(map.Bounds.Width * 200, w);
        Assert.Equal(map.Bounds.Height * 200, h);
    }

    [Theory]
    [InlineData("761624", PartyTier.Tier2, 5, "barrowmaze-761624-tier2-5rooms.webp")]
    [InlineData("MAP-107", PartyTier.Tier1, 12, "barrowmaze-MAP-107-tier1-12rooms.webp")]
    [InlineData("my crypt/../æ?", PartyTier.Tier3, 2, "barrowmaze-my_crypt______-tier3-2rooms.webp")]
    [InlineData("  ", PartyTier.Tier1, 3, "barrowmaze-crypt-tier1-3rooms.webp")]
    public void File_name_has_seed_tier_and_rooms(string seed, PartyTier tier, int rooms, string expected) =>
        Assert.Equal(expected, MapExport.FileName(seed, tier, rooms));

    [Fact]
    public void Gm_map_file_name_ends_in_gm() =>
        Assert.Equal("barrowmaze-761624-tier2-5rooms-gm.webp", MapExport.FileName("761624", PartyTier.Tier2, 5, gm: true));

    [Fact]
    public void Long_seeds_are_cut()
    {
        var name = MapExport.FileName(new string('a', 100), PartyTier.Tier1, 2);
        Assert.Equal($"barrowmaze-{new string('a', 40)}-tier1-2rooms.webp", name);
    }
}
