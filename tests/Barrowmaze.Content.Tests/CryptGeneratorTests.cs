using Barrowmaze.Core.Content;
using Barrowmaze.Core.Generation;
using Barrowmaze.Core.Model;
using Xunit;

namespace Barrowmaze.Content.Tests;

public class CryptGeneratorTests
{
    private static readonly CryptGenerator Generator = CryptGenerator.CreateDefault(CoreContent.CreateRegistry());

    private static string Describe(Crypt c) => string.Join("|",
        new[] { c.Seed, c.Level.ToString(), c.Condition, c.Door.ToString(), c.PlunderedOccupants ?? "" }
        .Concat(c.Chambers.Select(ch => $"{ch.Geomorph};{ch.Contents};{ch.Feature};{ch.Monster};{ch.Trap};{string.Join(",", ch.GraveGoods)};{ch.Plundered}")));

    [Fact]
    public void Same_seed_gives_same_crypt()
    {
        var a = Generator.Generate(new GenerationSettings { Seed = "BARROW-1" });
        var b = Generator.Generate(new GenerationSettings { Seed = "BARROW-1" });
        Assert.Equal(Describe(a), Describe(b));
    }

    [Fact]
    public void Different_seeds_give_different_crypts()
    {
        var crypts = Enumerable.Range(0, 20).Select(i => Describe(Generator.Generate(new GenerationSettings { Seed = $"S{i}" }))).ToHashSet();
        Assert.True(crypts.Count > 15);
    }

    [Fact]
    public void Settings_override_level_and_chamber_count()
    {
        var crypt = Generator.Generate(new GenerationSettings { Seed = "x", Tier = PartyTier.Tier3, ExtraChambers = 3 });
        Assert.Equal(PartyTier.Tier3, crypt.Level);
        Assert.Equal(4, crypt.Chambers.Count);
    }

    [Fact]
    public void Thousand_crypts_follow_the_rules()
    {
        for (int i = 0; i < 1000; i++)
        {
            var crypt = Generator.Generate(new GenerationSettings { Seed = $"rule-{i}" });

            Assert.InRange(crypt.Chambers.Count, 2, 5);
            Assert.False(string.IsNullOrEmpty(crypt.Condition));
            Assert.NotNull(crypt.Entrance.Feature);
            Assert.DoesNotContain("{", Describe(crypt));

            var door = crypt.Door;
            Assert.NotNull(door.Type);
            Assert.Equal(door.Type!.HasState, door.State is not null);
            if (!door.Type.StairsPossible) Assert.False(door.HasStairs);

            foreach (var chamber in crypt.Chambers.Skip(1))
                if (chamber.Contents is not null)
                    Assert.NotEqual(ContentsSpecial.Plundered, chamber.Contents.Special);

            Assert.Equal(crypt.Plundered, crypt.PlunderedOccupants is not null);
            Assert.Equal(crypt.Plundered, crypt.Entrance.Plundered);

            foreach (var chamber in crypt.Chambers)
            {
                Assert.Empty(chamber.PendingGoods);
                Assert.Equal(chamber.Contents?.Monster == true, chamber.Monster is not null);
                Assert.Equal(chamber.Contents?.Trap == true, chamber.Trap is not null);
                if (chamber.Plundered && !chamber.IsEntrance) Assert.Null(chamber.Contents);
            }
        }
    }

    [Fact]
    public void All_results_appear_over_many_crypts()
    {
        var crypts = Enumerable.Range(0, 2000).Select(i => Generator.Generate(new GenerationSettings { Seed = $"cover-{i}" })).ToList();
        Assert.Contains(crypts, c => c.Plundered);
        Assert.Contains(crypts, c => c.Chambers.Any(ch => ch.GraveGoods.Any(g => g.Exceptional is not null)));
        Assert.Contains(crypts, c => c.Chambers.Any(ch => ch.GraveGoods.Any(g => g.Type == GraveGoodsType.Coin && g.Value.Coin != Coin.Gold)));
        Assert.Contains(crypts, c => c.Chambers.Any(ch => !ch.IsEntrance && ch.Feature is not null));
        Assert.Contains(crypts, c => c.Door.HasStairs);
    }

    /// <summary>
    /// Fingerprint of the table picks for fixed seeds. First taken before map layout existed (phase 3, f944cc0);
    /// renewed once when the level and room-count rolls moved to their own forked streams.
    /// Layout uses its own forked RNG, so adding or changing it must not change any table result.
    /// The text is built in the invariant culture, because money amounts format with the current
    /// culture's digit grouping ("1 400" in nb-NO, "1,400" in en-US) and the hash must be the same on every machine.
    /// </summary>
    [Fact]
    public void Table_picks_are_unchanged_by_layout()
    {
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        string text;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            text = string.Join("\n", Enumerable.Range(0, 200).Select(i => Describe(Generator.Generate(new GenerationSettings { Seed = $"golden-{i}" }))));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = culture;
        }

        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));
        Assert.Equal(ExpectedHash, hash);
    }

    private const string ExpectedHash = "642364145E7A536845E931225807779176CE07807009101D005E945FC9391CA4";

    [Fact]
    public void Log_records_picks()
    {
        var crypt = Generator.Generate(new GenerationSettings { Seed = "log" });
        Assert.Contains(crypt.Log.Records, r => r.TableId == TableIds.CryptCondition);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(6)]
    [InlineData(11)]
    public void Room_count_setting_gives_that_many_chambers_and_a_full_layout(int extra)
    {
        for (int i = 0; i < 20; i++)
        {
            var crypt = Generator.Generate(new GenerationSettings { Seed = $"rooms-{extra}-{i}", ExtraChambers = extra });
            Assert.Equal(extra + 1, crypt.Chambers.Count);
            Assert.Equal(extra + 1, crypt.Layout!.Placements.Count);
            Assert.Equal(extra, crypt.Layout.Connections.Count);
        }
    }

    [Fact]
    public void Generate_rejects_too_many_rooms() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Generator.Generate(new GenerationSettings { Seed = "x", ExtraChambers = 12 }));
}
