using Barrowmaze.Core.Content;
using Barrowmaze.Core.Randomness;
using Barrowmaze.Core.Tables;
using Xunit;
using static Barrowmaze.Core.Tables.TableActions;

namespace Barrowmaze.Core.Tests;

public class RandomTableTests
{
    [Fact]
    public void Weights_control_frequency()
    {
        var registry = new ContentRegistry();
        registry.RegisterTable<string>("condition").Add("Dry", weight: 4).Add("Ankle").Add("Knee");
        var picker = new TablePicker(registry, new SeededRng(1));

        var picks = Enumerable.Range(0, 12_000).Select(_ => picker.Pick<string>("condition")).ToList();

        Assert.InRange(picks.Count(p => p == "Dry"), 7_600, 8_400);   // 4/6
        Assert.InRange(picks.Count(p => p == "Knee"), 1_700, 2_300);  // 1/6
    }

    [Fact]
    public void Same_seed_gives_same_picks()
    {
        var registry = new ContentRegistry();
        registry.RegisterTable<int>("n").Add(1).Add(2).Add(3).Add(4);
        var a = new TablePicker(registry, new SeededRng(8));
        var b = new TablePicker(registry, new SeededRng(8));
        Assert.Equal(Enumerable.Range(0, 50).Select(_ => a.Pick<int>("n")), Enumerable.Range(0, 50).Select(_ => b.Pick<int>("n")));
    }

    [Fact]
    public void PickFrom_follows_link()
    {
        var registry = new ContentRegistry();
        registry.RegisterTable<string>("low").Add(PickFrom("high"));
        registry.RegisterTable<string>("high").Add("Vampire");
        var log = new PickLog();

        var result = new TablePicker(registry, new SeededRng(1), log).Pick<string>("low");

        Assert.Equal("Vampire", result);
        Assert.Equal(new[] { "low", "high" }, log.Records.Select(r => r.TableId));
    }

    [Fact]
    public void PickAgain_never_returns_itself()
    {
        var registry = new ContentRegistry();
        registry.RegisterTable<string>("contents").Add("Empty").Add(PickAgain, weight: 10);
        var picker = new TablePicker(registry, new SeededRng(2));

        Assert.All(Enumerable.Range(0, 200).Select(_ => picker.Pick<string>("contents")), v => Assert.Equal("Empty", v));
    }

    [Fact]
    public void Zero_or_negative_weight_is_rejected()
    {
        var table = new RandomTable<string>("t");
        Assert.Throws<ArgumentOutOfRangeException>(() => table.Add("x", weight: 0));
    }

    [Fact]
    public void Empty_table_cannot_be_picked()
    {
        var registry = new ContentRegistry();
        registry.RegisterTable<string>("empty");
        Assert.Throws<InvalidOperationException>(() => new TablePicker(registry, new SeededRng(1)).Pick<string>("empty"));
    }
}
