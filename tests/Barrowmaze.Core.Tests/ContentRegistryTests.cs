using Barrowmaze.Core.Content;
using Barrowmaze.Core.Tables;
using Xunit;
using static Barrowmaze.Core.Tables.TableActions;

namespace Barrowmaze.Core.Tests;

public class ContentRegistryTests
{
    private sealed class Pack(string name, Action<ContentRegistry> register) : IContentPack
    {
        public string Name => name;
        public void Register(ContentRegistry registry) => register(registry);
    }

    [Fact]
    public void Duplicate_id_throws()
    {
        var registry = new ContentRegistry();
        registry.RegisterTable<string>("a").Add("x");
        Assert.Throws<InvalidOperationException>(() => registry.RegisterTable<string>("a"));
    }

    [Fact]
    public void Wrong_type_throws()
    {
        var registry = new ContentRegistry();
        registry.RegisterTable<string>("a").Add("x");
        Assert.Throws<InvalidOperationException>(() => registry.Get<int>("a"));
    }

    [Fact]
    public void Missing_id_throws()
    {
        Assert.Throws<KeyNotFoundException>(() => new ContentRegistry().Get("nope"));
    }

    [Fact]
    public void Later_pack_can_extend_a_table()
    {
        var registry = ContentRegistry.From(
            new Pack("base", r => r.RegisterTable<string>("monsters").Add("Skeleton")),
            new Pack("homebrew", r => r.Extend<string>("monsters").Add("Barrow Hound")));

        Assert.Equal(new[] { "Skeleton", "Barrow Hound" }, registry.Get<string>("monsters").Entries.Select(e => e.Value));
    }

    [Fact]
    public void Validator_accepts_good_content()
    {
        var registry = new ContentRegistry();
        registry.RegisterTable<string>("low").Add("Skeleton").Add(PickFrom("high"));
        registry.RegisterTable<string>("high").Add("Vampire");
        Assert.Empty(ContentValidator.Validate(registry));
    }

    [Fact]
    public void Validator_reports_problems()
    {
        var registry = new ContentRegistry();
        registry.RegisterTable<string>("empty");
        registry.RegisterTable<string>("broken-link").Add(PickFrom("missing"));
        registry.RegisterTable<int>("numbers").Add(1);
        registry.RegisterTable<string>("wrong-type").Add(PickFrom("numbers"));
        registry.RegisterTable<string>("loop-a").Add(PickFrom("loop-b"));
        registry.RegisterTable<string>("loop-b").Add(PickFrom("loop-a"));

        var errors = ContentValidator.Validate(registry);

        Assert.Contains(errors, e => e.Contains("'empty' is empty"));
        Assert.Contains(errors, e => e.Contains("missing table 'missing'"));
        Assert.Contains(errors, e => e.Contains("'wrong-type'") && e.Contains("types must match"));
        Assert.Contains(errors, e => e.Contains("'loop-a' can never produce a value"));
    }
}
