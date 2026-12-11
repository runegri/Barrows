using Barrowmaze.Core.Content;
using Barrowmaze.Core.Generation;
using Barrowmaze.Core.Model;

namespace Barrowmaze.Content.Tests;

public class PartyLevelTests
{
    private static readonly CryptGenerator Generator = CryptGenerator.CreateDefault(CoreContent.CreateRegistry());

    private static Crypt Make(string seed, PartyTier? level) => Generator.Generate(new GenerationSettings { Seed = seed, Tier = level });

    /// <summary>Results that do not depend on the level: geomorphs, map, condition, door, contents. (Plundered occupants can include a level-band monster.)</summary>
    private static string LevelIndependent(Crypt c) => string.Join("|",
        new[] { c.Seed, c.Condition, c.Door.ToString(), c.Plundered.ToString() }
        .Concat(c.Chambers.Select(ch => $"{ch.Geomorph.Id};{ch.Contents};{ch.Plundered}"))
        .Concat(c.Layout!.Placements.Select(p => $"{p.OffsetX},{p.OffsetY},{p.Rotation}")));

    private static string Everything(Crypt c) => LevelIndependent(c) + "|" + c.PlunderedOccupants + "|" + string.Join("|",
        c.Chambers.Select(ch => $"{ch.Feature};{ch.Monster};{ch.Trap};{string.Join(",", ch.GraveGoods)}"));

    [Theory]
    [InlineData(PartyTier.Tier1)]
    [InlineData(PartyTier.Tier2)]
    [InlineData(PartyTier.Tier3)]
    public void Same_seed_and_level_give_the_same_crypt(PartyTier level)
    {
        for (int i = 0; i < 50; i++)
        {
            var a = Make($"lvl-{i}", level);
            var b = Make($"lvl-{i}", level);
            Assert.Equal(level, a.Level);
            Assert.Equal(Everything(a), Everything(b));
        }
    }

    [Fact]
    public void Changing_the_level_keeps_map_and_contents_but_changes_level_results()
    {
        int differs = 0;
        for (int i = 0; i < 200; i++)
        {
            var low = Make($"lvl-{i}", PartyTier.Tier1);
            var high = Make($"lvl-{i}", PartyTier.Tier3);
            Assert.Equal(LevelIndependent(low), LevelIndependent(high));
            if (Everything(low) != Everything(high)) differs++;
        }
        // Monsters and grave goods values come from per-level tables, so most crypts change.
        Assert.True(differs > 100, $"only {differs} of 200 crypts changed with the level");
    }

    [Fact]
    public void Chosen_values_give_the_same_crypt_as_rolling_them()
    {
        for (int i = 0; i < 300; i++)
        {
            var rolled = Generator.Generate(new GenerationSettings { Seed = $"same-{i}" });
            var chosen = Generator.Generate(new GenerationSettings
            {
                Seed = $"same-{i}", Tier = rolled.Level, ExtraChambers = rolled.Chambers.Count - 1,
            });
            Assert.Equal(Everything(rolled), Everything(chosen));
        }
    }

    [Fact]
    public void Choosing_one_value_keeps_the_other_roll()
    {
        for (int i = 0; i < 100; i++)
        {
            var rolled = Generator.Generate(new GenerationSettings { Seed = $"keep-{i}" });
            var level = Generator.Generate(new GenerationSettings { Seed = $"keep-{i}", Tier = PartyTier.Tier3 });
            var rooms = Generator.Generate(new GenerationSettings { Seed = $"keep-{i}", ExtraChambers = 11 });
            Assert.Equal(rolled.Chambers.Count, level.Chambers.Count);
            Assert.Equal(rolled.Level, rooms.Level);
        }
    }
}
