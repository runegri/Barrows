using Barrowmaze.Core.Content;
using Barrowmaze.Core.Model;
using Xunit;

namespace Barrowmaze.Content.Tests;

public class CoreContentTests
{
    private static readonly ContentRegistry Registry = CoreContent.CreateRegistry();

    [Fact]
    public void All_content_is_valid()
    {
        var errors = ContentValidator.Validate(Registry);
        Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors));
    }

    /// <summary>Total weight must equal the PDF's die size, so the odds match the book.</summary>
    [Theory]
    [InlineData(TableIds.EntranceGeomorph, 8)]
    [InlineData(TableIds.ChamberGeomorph, 8)]
    [InlineData(TableIds.CryptCondition, 6)]
    [InlineData(TableIds.DoorType, 6)]
    [InlineData(TableIds.DoorState, 6)]
    [InlineData(TableIds.EntranceFeature, 36)] // d12 × d6 sub-rolls (each feature weight 3)
    [InlineData(TableIds.CryptContents, 12)]
    [InlineData(TableIds.PlunderedOccupants, 8)]
    [InlineData(TableIds.LevelBand, 3)]
    [InlineData("monsters-Tier1", 20)]
    [InlineData("monsters-Tier2", 20)]
    [InlineData("monsters-Tier3", 20)]
    [InlineData(TableIds.GraveGoodsType, 20)]
    [InlineData(TableIds.CoinType, 20)]
    [InlineData("grave-goods-value-Tier1", 12)]
    [InlineData("grave-goods-value-Tier2", 12)]
    [InlineData("grave-goods-value-Tier3", 12)]
    [InlineData("grave-goods-exceptional-amphora", 6)]
    [InlineData("grave-goods-exceptional-goblet", 8)]
    [InlineData("grave-goods-kind-jewelry", 10)]
    [InlineData("grave-goods-exceptional-jewelry", 10)]
    [InlineData("grave-goods-exceptional-coin", 20)]
    [InlineData("grave-goods-exceptional-gems", 12)]
    [InlineData("grave-goods-exceptional-scrolls", 12)]
    [InlineData(TableIds.Trap, 6)]
    [InlineData("trap-pit", 4)]
    [InlineData("trap-melee", 4)]
    [InlineData("trap-ranged", 4)]
    [InlineData("trap-gas", 4)]
    [InlineData("trap-magical", 4)]
    [InlineData("trap-curse", 4)]
    public void Tables_match_pdf_die_size(string tableId, int dieSize)
    {
        Assert.Equal(dieSize, Registry.Get(tableId).TotalWeight);
    }

    [Fact]
    public void Every_grave_goods_type_except_magic_item_has_exceptional_table()
    {
        foreach (var type in Enum.GetValues<GraveGoodsType>().Where(t => t != GraveGoodsType.MagicItem))
            Assert.True(Registry.Contains(TableIds.ForGoods(TableIds.GraveGoodsExceptional, type)), type.ToString());
    }
}
