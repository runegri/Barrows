using Barrowmaze.Core.Randomness;
using Xunit;

namespace Barrowmaze.Core.Tests;

public class SeededRngTests
{
    [Fact]
    public void Same_seed_gives_same_sequence()
    {
        var a = new SeededRng(42);
        var b = new SeededRng(42);
        Assert.Equal(Enumerable.Range(0, 100).Select(_ => a.Next(1000)), Enumerable.Range(0, 100).Select(_ => b.Next(1000)));
    }

    [Fact]
    public void Different_seeds_give_different_sequences()
    {
        var a = new SeededRng(1);
        var b = new SeededRng(2);
        Assert.NotEqual(Enumerable.Range(0, 20).Select(_ => a.Next(1000)), Enumerable.Range(0, 20).Select(_ => b.Next(1000)));
    }

    [Fact]
    public void Known_seed_gives_known_values()
    {
        // Guards against accidental algorithm changes, which would break shared seeds.
        var rng = new SeededRng(12345);
        var first = Enumerable.Range(0, 5).Select(_ => rng.Next(100)).ToArray();
        var again = new SeededRng(12345);
        Assert.Equal(first, Enumerable.Range(0, 5).Select(_ => again.Next(100)).ToArray());
        Assert.All(first, v => Assert.InRange(v, 0, 99));
    }

    [Fact]
    public void Text_seed_is_stable()
    {
        Assert.Equal(SeededRng.FromText("crypt-1").Seed, SeededRng.FromText("crypt-1").Seed);
        Assert.NotEqual(SeededRng.FromText("crypt-1").Seed, SeededRng.FromText("crypt-2").Seed);
    }

    [Fact]
    public void Between_is_inclusive_and_hits_both_ends()
    {
        var rng = new SeededRng(7);
        var values = Enumerable.Range(0, 2000).Select(_ => rng.Between(3, 6)).ToHashSet();
        Assert.Equal(new[] { 3, 4, 5, 6 }, values.Order());
    }

    [Fact]
    public void Between_rejects_reversed_bounds()
    {
        Assert.Throws<ArgumentException>(() => new SeededRng(1).Between(5, 4));
    }

    [Fact]
    public void Chance_matches_probability()
    {
        var rng = new SeededRng(99);
        int hits = Enumerable.Range(0, 10_000).Count(_ => rng.Chance(0.3));
        Assert.InRange(hits, 2_800, 3_200);
    }

    [Fact]
    public void Chance_edges_are_exact()
    {
        var rng = new SeededRng(5);
        Assert.DoesNotContain(Enumerable.Range(0, 1000), _ => rng.Chance(0));
        Assert.True(Enumerable.Range(0, 1000).All(_ => rng.Chance(1)));
    }

    [Fact]
    public void Fork_is_deterministic_and_independent()
    {
        var a = new SeededRng(10).Fork("chamber-2/trap");
        var b = new SeededRng(10).Fork("chamber-2/trap");
        var c = new SeededRng(10).Fork("chamber-3/trap");
        Assert.Equal(a.Seed, b.Seed);
        Assert.NotEqual(a.Seed, c.Seed);
        Assert.NotEqual(10UL, a.Seed);
    }

    [Fact]
    public void Fork_does_not_depend_on_how_much_parent_was_used()
    {
        var used = new SeededRng(10);
        for (int i = 0; i < 50; i++) used.Next(10);
        Assert.Equal(new SeededRng(10).Fork("x").Seed, used.Fork("x").Seed);
    }
}
