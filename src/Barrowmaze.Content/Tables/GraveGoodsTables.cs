using Barrowmaze.Core.Content;
using Barrowmaze.Core.Model;

namespace Barrowmaze.Content.Tables;

/// <summary>Step 7: Grave Goods type, coin type, value by level band, and the exceptional value sub-tables.</summary>
public static class GraveGoodsTables
{
    public static void Register(ContentRegistry r)
    {
        r.RegisterTable<GraveGoodsType>(TableIds.GraveGoodsType)
         .Add(GraveGoodsType.Amphora, weight: 3)
         .Add(GraveGoodsType.Goblet, weight: 3)
         .Add(GraveGoodsType.Jewelry, weight: 4)
         .Add(GraveGoodsType.Coin, weight: 3)
         .Add(GraveGoodsType.Gems, weight: 3)
         .Add(GraveGoodsType.Scrolls, weight: 2)
         .Add(GraveGoodsType.MagicItem, weight: 2);

        // If coin: the value is in this coin instead of gp.
        r.RegisterTable<Coin>(TableIds.CoinType)
         .Add(Coin.Copper, weight: 5)
         .Add(Coin.Electrum, weight: 5)
         .Add(Coin.Silver, weight: 4)
         .Add(Coin.Gold, weight: 4)
         .Add(Coin.Platinum, weight: 2);

        // Value: PDF rows 1, 2–3, 4–6, 7–9, 10–11, 12 on a d12.
        AddValues(r, PartyTier.Tier1, 50, 100, 200, 300, 400, 500);
        AddValues(r, PartyTier.Tier2, 550, 600, 700, 800, 900, 1000);
        AddValues(r, PartyTier.Tier3, 1050, 1400, 1800, 2200, 2600, 3000);

        r.RegisterTable<GoodsDetail>(TableIds.ForGoods(TableIds.GraveGoodsExceptional, GraveGoodsType.Amphora))
         .Add(new("Decorative", new Money(300)), weight: 2)
         .Add(new("Ornate", new Money(400)), weight: 2)
         .Add(new("Commemorative", new Money(500)), weight: 2);

        r.RegisterTable<GoodsDetail>(TableIds.ForGoods(TableIds.GraveGoodsExceptional, GraveGoodsType.Goblet))
         .Add(new("Wrought Silver", new Money(300)), weight: 3)
         .Add(new("Wrought Gold", new Money(400)), weight: 3)
         .Add(new("Wrought Silver with Gems", new Money(800)))
         .Add(new("Wrought Gold with Gems", new Money(1000)));

        // Jewelry: the type is always picked; the material only if exceptional.
        r.RegisterTable<string>(TableIds.ForGoods(TableIds.GraveGoodsKind, GraveGoodsType.Jewelry))
         .Add("Bracelet")
         .Add("Broach")
         .Add("Circlet")
         .Add("Earring")
         .Add("Necklace")
         .Add("Ring")
         .Add("Bracers")
         .Add("Cloak Clasp")
         .Add("Belt Buckle")
         .Add("Scabbard (inlaid with)");

        r.RegisterTable<GoodsDetail>(TableIds.ForGoods(TableIds.GraveGoodsExceptional, GraveGoodsType.Jewelry))
         .Add(new("Ivory", new Money(100)))
         .Add(new("Jade", new Money(200)))
         .Add(new("Coral", new Money(300)))
         .Add(new("Silver", new Money(400)))
         .Add(new("Electrum", new Money(450)))
         .Add(new("Gold", new Money(500)))
         .Add(new("Platinum", new Money(600)))
         .Add(new("Silver with Gems", new Money(800)))
         .Add(new("Gold with Gems", new Money(1000)))
         .Add(new("Platinum with Gems", new Money(1200)));

        r.RegisterTable<GoodsDetail>(TableIds.ForGoods(TableIds.GraveGoodsExceptional, GraveGoodsType.Coin))
         .Add(new("Copper", new Money(1000, Coin.Copper)), weight: 5)
         .Add(new("Silver", new Money(800, Coin.Silver)), weight: 5)
         .Add(new("Electrum", new Money(600, Coin.Electrum)), weight: 4)
         .Add(new("Gold", new Money(400, Coin.Gold)), weight: 4)
         .Add(new("Platinum", new Money(50, Coin.Platinum)), weight: 2);

        r.RegisterTable<GoodsDetail>(TableIds.ForGoods(TableIds.GraveGoodsExceptional, GraveGoodsType.Gems))
         .Add(new("Azurite", new Money(50)))
         .Add(new("Lapis Lazuli", new Money(75)))
         .Add(new("Tiger Eye", new Money(100)))
         .Add(new("Bloodstone", new Money(100)))
         .Add(new("Moonstone", new Money(200)))
         .Add(new("Sardonyx", new Money(300)))
         .Add(new("Amethyst", new Money(300)))
         .Add(new("Aquamarine", new Money(400)))
         .Add(new("Pearl", new Money(500)))
         .Add(new("Black Sapphire", new Money(500)))
         .Add(new("Emerald", new Money(800)))
         .Add(new("Diamond", new Money(1000)));

        r.RegisterTable<GoodsDetail>(TableIds.ForGoods(TableIds.GraveGoodsExceptional, GraveGoodsType.Scrolls))
         .Add(new("Ancient star charts", new Money(50)))
         .Add(new("Personal papers", new Money(100)))
         .Add(new("Holy writs", new Money(150)))
         .Add(new("Sheet music", new Money(200)))
         .Add(new("Folktales of lost tribe", new Money(250)))
         .Add(new("Bestiary", new Money(300)))
         .Add(new("Love letter from ancient hero", new Money(350)))
         .Add(new("Map with secret Barrowmaze entrance", new Money(400)))
         .Add(new("Potion formula", new Money(500)))
         .Add(new GoodsDetail("Scroll of Protection (GM's choice)"))
         .Add(new GoodsDetail("4 Spell Scrolls with cleric spells (GM's choice)"))
         .Add(new GoodsDetail("4 Spell Scrolls with wizard spells (GM's choice)"));
    }

    private static void AddValues(ContentRegistry r, PartyTier tier, params int[] values)
    {
        int[] weights = [1, 2, 3, 3, 2, 1];
        var table = r.RegisterTable<int>(TableIds.ForLevel(TableIds.GraveGoodsValue, tier));
        for (int i = 0; i < values.Length; i++)
            table.Add(values[i], weights[i]);
    }
}
