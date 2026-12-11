using Barrowmaze.Core.Randomness;
using Xunit;

namespace Barrowmaze.Core.Tests;

public class IntRangeTests
{
    [Fact]
    public void Pick_stays_in_range()
    {
        var range = new IntRange(6, 12);
        var rng = new SeededRng(3);
        Assert.All(Enumerable.Range(0, 500).Select(_ => range.Pick(rng)), v => Assert.InRange(v, 6, 12));
    }

    [Fact]
    public void Int_converts_to_exact_range()
    {
        IntRange one = 1;
        Assert.Equal(IntRange.Exactly(1), one);
        Assert.Equal("1", one.ToString());
        Assert.Equal("6–12", new IntRange(6, 12).ToString());
    }

    [Fact]
    public void Invalid_ranges_throw()
    {
        Assert.Throws<ArgumentException>(() => new IntRange(5, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => new IntRange(-1, 2));
    }
}
