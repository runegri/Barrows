using Barrowmaze.Core.Content;
using Barrowmaze.Core.Model;

namespace Barrowmaze.Core.Generation.Steps;

/// <summary>
/// Step 7: type, value by level band (in the coin type if coin), 1-in-8 chance of exceptional value.
/// Optional tables per type: "grave-goods-kind-{type}" (always) and "grave-goods-exceptional-{type}".
/// </summary>
public sealed class GraveGoodsStep : IGenerationStep
{
    public const double ExceptionalChance = 1.0 / 8.0;

    public string Name => "Step 7: Grave goods";

    public void Execute(GenerationContext context)
    {
        foreach (var chamber in context.Crypt.Chambers)
        {
            foreach (var link in chamber.PendingGoods)
                chamber.GraveGoods.Add(Create(context, link.ForcedType));
            chamber.PendingGoods.Clear();
        }
    }

    public static GraveGoods Create(GenerationContext context, GraveGoodsType? forcedType = null)
    {
        var type = forcedType ?? context.Pick<GraveGoodsType>(TableIds.GraveGoodsType);
        var coin = type == GraveGoodsType.Coin ? context.Pick<Coin>(TableIds.CoinType) : Coin.Gold;
        var amount = context.PickForLevel<int>(TableIds.GraveGoodsValue);

        string? kind = null;
        var kindTable = TableIds.ForGoods(TableIds.GraveGoodsKind, type);
        if (context.Content.Contains(kindTable))
            kind = context.Expand(context.Pick<string>(kindTable));

        GoodsDetail? exceptional = null;
        var exceptionalTable = TableIds.ForGoods(TableIds.GraveGoodsExceptional, type);
        if (context.Content.Contains(exceptionalTable) && context.Rng.Chance(ExceptionalChance))
        {
            var detail = context.Pick<GoodsDetail>(exceptionalTable);
            exceptional = detail with { Description = context.Expand(detail.Description) };
        }

        return new GraveGoods { Type = type, Value = new Money(amount, coin), Kind = kind, Exceptional = exceptional };
    }
}
