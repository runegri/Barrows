using Barrowmaze.Core.Content;
using Barrowmaze.Core.Model;

namespace Barrowmaze.Content.Tables;

/// <summary>
/// Step 4: Crypt Entrance Feature. The PDF rolls 1d12, then 1d6 for some sub-types.
/// Each feature has weight 3 here; features with three sub-types are split into three rows of weight 1.
/// </summary>
public static class EntranceFeatureTables
{
    public static void Register(ContentRegistry r)
    {
        r.RegisterTable<FeatureEntry>(TableIds.EntranceFeature)
         // 1 Statue
         .Add(new("Statue: Nergal"))
         .Add(new("Statue: Animated"))
         .Add(new("Statue: Hero with Magical {magic-weapon} {magic-weapon-bonus@level}"))
         // 2 Sarcophagus (substitute monsters for campaign theme/PC level)
         .Add(new("Sarcophagus: Skeletal Remains"))
         .Add(new("Sarcophagus: Zombie"))
         .Add(new("Sarcophagus: Mummy"))
         // 3 Altar
         .Add(new("Altar: Nergal"))
         .Add(new("Altar: Orcus"))
         .Add(new("Altar: Set"))
         // 4–12
         .Add(new("Burial Alcoves ({2-40}): alcoves possess grave goods", new GoodsLink()), weight: 3)
         .Add(new("Frescos or Bas Relief: GM's choice"), weight: 3)
         .Add(new("Curtains or Tapestries: only 20% are valuable", new GoodsLink(Chance: 0.2)), weight: 3)
         .Add(new("Throne: Aligned to Lawful. Make next Save attempt."))
         .Add(new("Throne: Aligned to Neutral. Make next Save attempt."))
         .Add(new("Throne: Aligned to Chaotic. Make next Save attempt."))
         .Add(new("Strange Dark Pool(s) ({1-2}): effect at GM's discretion"), weight: 3)
         .Add(new("Woven Funerary Baskets: Skulls"))
         .Add(new("Woven Funerary Baskets: Rotted Grain"))
         .Add(new("Woven Funerary Baskets: Coin", new GoodsLink(ForcedType: GraveGoodsType.Coin)))
         .Add(new("Pillars with Gemstones: {3-6} stones worth 100–400gp each"), weight: 3)
         .Add(new("Secret Door: stash of grave goods", new GoodsLink()), weight: 3)
         .Add(new("Partially Collapsed: 1–2 chance on d6 per 10 minutes of further collapse (2d6 damage, half on save)"), weight: 3);

        r.RegisterTable<string>("magic-weapon")
         .Add("Sword")
         .Add("Mace")
         .Add("Bow");

        r.RegisterTable<string>(TableIds.ForLevel("magic-weapon-bonus", PartyTier.Tier1)).Add("+1");
        r.RegisterTable<string>(TableIds.ForLevel("magic-weapon-bonus", PartyTier.Tier2)).Add("+2");
        r.RegisterTable<string>(TableIds.ForLevel("magic-weapon-bonus", PartyTier.Tier3)).Add("+3");
    }
}
