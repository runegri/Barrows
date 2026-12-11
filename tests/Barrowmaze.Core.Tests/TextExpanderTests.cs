using Barrowmaze.Core.Content;
using Barrowmaze.Core.Randomness;
using Barrowmaze.Core.Tables;
using Xunit;

namespace Barrowmaze.Core.Tests;

public class TextExpanderTests
{
    private static TextExpander Create(ContentRegistry registry, PartyTier level = PartyTier.Tier1) =>
        new(new TablePicker(registry, new SeededRng(4)), level);

    [Fact]
    public void Number_range_is_filled()
    {
        var expander = Create(new ContentRegistry());
        for (int i = 0; i < 100; i++)
        {
            var text = expander.Expand("Alcoves ({2-40})");
            var n = int.Parse(text["Alcoves (".Length..^1]);
            Assert.InRange(n, 2, 40);
        }
    }

    [Fact]
    public void Table_placeholder_is_filled_and_nested()
    {
        var registry = new ContentRegistry();
        registry.RegisterTable<string>("weapon").Add("Magical {metal} Sword");
        registry.RegisterTable<string>("metal").Add("Silver");
        Assert.Equal("Hero with Magical Silver Sword", Create(registry).Expand("Hero with {weapon}"));
    }

    [Fact]
    public void Level_placeholder_uses_crypt_level()
    {
        var registry = new ContentRegistry();
        registry.RegisterTable<string>("bonus-Tier1").Add("+1");
        registry.RegisterTable<string>("bonus-Tier2").Add("+2");
        registry.RegisterTable<string>("bonus-Tier3").Add("+3");
        Assert.Equal("Sword +2", Create(registry, PartyTier.Tier2).Expand("Sword {bonus@level}"));
    }

    [Fact]
    public void Text_without_placeholders_is_unchanged()
    {
        Assert.Equal("Dry", Create(new ContentRegistry()).Expand("Dry"));
    }

    [Fact]
    public void Referenced_tables_include_every_level()
    {
        var ids = TextExpander.ReferencedTables("{a} {2-4} {b@level}").ToList();
        Assert.Equal(new[] { "a", "b-Tier1", "b-Tier2", "b-Tier3" }, ids);
    }

    [Fact]
    public void Validator_reports_missing_placeholder_table()
    {
        var registry = new ContentRegistry();
        registry.RegisterTable<string>("t").Add("Statue of {missing}");
        Assert.Contains(ContentValidator.Validate(registry), e => e.Contains("missing table 'missing'"));
    }

    [Fact]
    public void Filtered_pick_skips_excluded_values()
    {
        var registry = new ContentRegistry();
        registry.RegisterTable<string>("contents").Add("Empty").Add("Plundered", weight: 50);
        var picker = new TablePicker(registry, new SeededRng(1));
        Assert.All(Enumerable.Range(0, 100).Select(_ => picker.Pick<string>("contents", v => v != "Plundered")), v => Assert.Equal("Empty", v));
    }
}
