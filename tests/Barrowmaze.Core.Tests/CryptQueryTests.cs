using Barrowmaze.Core.Content;
using Barrowmaze.Core.Generation;

namespace Barrowmaze.Core.Tests;

public class CryptQueryTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("?")]
    [InlineData("?other=1")]
    public void Missing_values_mean_new_seed_and_random_level(string? query)
    {
        Assert.Equal(new CryptQuery(null, null), CryptQuery.Parse(query));
    }

    [Theory]
    [InlineData("?seed=K7QM-2XPA&tier=Tier1", "K7QM-2XPA", PartyTier.Tier1)]
    [InlineData("seed=abc&tier=Tier2", "abc", PartyTier.Tier2)]
    [InlineData("?tier=Tier3&seed=x", "x", PartyTier.Tier3)]
    [InlineData("?SEED=x&TIER=Tier2", "x", PartyTier.Tier2)]
    public void Valid_values_are_read(string query, string seed, PartyTier level)
    {
        Assert.Equal(new CryptQuery(seed, level), CryptQuery.Parse(query));
    }

    [Theory]
    [InlineData("?seed=x&level=2-5")]
    [InlineData("?seed=x&level=")]
    [InlineData("?seed=x&level")]
    [InlineData("?seed=x&level=Levels4To6")]
    public void Invalid_level_means_random(string query)
    {
        Assert.Equal(new CryptQuery("x", null), CryptQuery.Parse(query));
    }

    [Fact]
    public void Empty_seed_means_new_seed()
    {
        Assert.Null(CryptQuery.Parse("?seed=%20&level=1-3").Seed);
    }

    [Theory]
    [InlineData("?seed=my%20crypt%20%26%20co", "my crypt & co")]
    [InlineData("?seed=my+crypt", "my crypt")]
    [InlineData("?seed=%C3%A6%C3%B8%C3%A5", "æøå")]
    [InlineData("?seed=a%3Db", "a=b")]
    public void Encoded_seeds_are_decoded(string query, string seed)
    {
        Assert.Equal(seed, CryptQuery.Parse(query).Seed);
    }

    [Fact]
    public void Formats_seed_and_level()
    {
        Assert.Equal("?seed=K7QM-2XPA&tier=Tier3", new CryptQuery("K7QM-2XPA", PartyTier.Tier3).ToQueryString());
        Assert.Equal("?seed=K7QM-2XPA", new CryptQuery("K7QM-2XPA", null).ToQueryString());
        Assert.Equal("?tier=Tier1", new CryptQuery(null, PartyTier.Tier1).ToQueryString());
        Assert.Equal("", new CryptQuery(" ", null).ToQueryString());
    }

    [Theory]
    [InlineData("my crypt & co", null)]
    [InlineData("æøå?#/", PartyTier.Tier2)]
    [InlineData("a=b&c", PartyTier.Tier1)]
    public void Format_and_parse_round_trip(string seed, PartyTier? level)
    {
        var query = new CryptQuery(seed, level);
        var text = query.ToQueryString();
        Assert.DoesNotContain(" ", text);
        Assert.Equal(query, CryptQuery.Parse(text));
    }

    [Fact]
    public void Settings_carry_seed_and_level()
    {
        var settings = new CryptQuery("x", PartyTier.Tier2).ToSettings();
        Assert.Equal("x", settings.Seed);
        Assert.Equal(PartyTier.Tier2, settings.Tier);
    }

    [Theory]
    [InlineData("?seed=x&rooms=2", 2)]
    [InlineData("?seed=x&rooms=12", 12)]
    [InlineData("?ROOMS=7&seed=x", 7)]
    [InlineData("?seed=x&rooms=%207", 7)]
    public void Valid_rooms_are_read(string query, int rooms) =>
        Assert.Equal(rooms, CryptQuery.Parse(query).Rooms);

    [Theory]
    [InlineData("?seed=x")]
    [InlineData("?seed=x&rooms=")]
    [InlineData("?seed=x&rooms=1")]
    [InlineData("?seed=x&rooms=13")]
    [InlineData("?seed=x&rooms=-3")]
    [InlineData("?seed=x&rooms=%2B5")]
    [InlineData("?seed=x&rooms=5.0")]
    [InlineData("?seed=x&rooms=five")]
    public void Missing_or_invalid_rooms_mean_random(string query) =>
        Assert.Null(CryptQuery.Parse(query).Rooms);

    [Fact]
    public void Formats_rooms_after_level_and_round_trips()
    {
        var q = new CryptQuery("761624", PartyTier.Tier3, 9);
        Assert.Equal("?seed=761624&tier=Tier3&rooms=9", q.ToQueryString());
        Assert.Equal(q, CryptQuery.Parse(q.ToQueryString()));
        Assert.Equal("?seed=x&rooms=3", new CryptQuery("x", null, 3).ToQueryString());
    }

    [Fact]
    public void Rooms_become_extra_chambers()
    {
        Assert.Equal(7, new CryptQuery("x", null, 8).ToSettings().ExtraChambers);
        Assert.Null(new CryptQuery("x", null).ToSettings().ExtraChambers);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(12)]
    [InlineData(-1)]
    public void Extra_chambers_out_of_range_are_rejected(int extra) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new GenerationSettings { ExtraChambers = extra }.Validate());

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    [InlineData(11)]
    public void Extra_chambers_in_range_are_accepted(int? extra) =>
        new GenerationSettings { ExtraChambers = extra }.Validate();
}
