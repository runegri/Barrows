using Barrowmaze.Core.Content;
using Barrowmaze.Core.Model;
using static Barrowmaze.Core.Tables.TableActions;

namespace Barrowmaze.Content.Tables;

/// <summary>Step 6: Determine Monsters. One table per level band; counts are min–max ranges.</summary>
public static class MonsterTables
{
    public static void Register(ContentRegistry r)
    {
        r.RegisterTable<PartyTier>(TableIds.LevelBand)
         .Add(PartyTier.Tier1)
         .Add(PartyTier.Tier2)
         .Add(PartyTier.Tier3);

        r.RegisterTable<MonsterEntry>(TableIds.ForLevel(TableIds.Monsters, PartyTier.Tier1))
         .Add(new("Skeleton", 1, 8))
         .Add(new("Giant Centipede", 1, 6))
         .Add(new("Giant Rat", 1, 10))
         .Add(new("Blood-Thirsty Spider", 1, 4))
         .Add(new("Crypt Shade", 1, 2))
         .Add(new MonsterEntry("Rot Grubs"))
         .Add(new MonsterEntry("Amber Mold"))
         .Add(new("Giant Spider", 1, 4))
         .Add(new("Zombie", 1, 6))
         .Add(new("Shadow", 1, 4))
         .Add(new("Ghoul", 1, 4))
         .Add(new("Giant Fire Beetle", 1, 6))
         .Add(new("Fossil Skeleton", 1, 6))
         .Add(new MonsterEntry("Gray Ooze", 1))
         .Add(new MonsterEntry("Coffer Corpse", 1))
         .Add(new("Barrow Guardian", 1, 2))
         .Add(new("Killer Scorpion", 1, 4))
         .Add(new MonsterEntry("Statue: Iron or Stone", 1))
         .Add(new MonsterEntry("Ochre Jelly", 1))
         .Add(PickFrom(TableIds.ForLevel(TableIds.Monsters, PartyTier.Tier2)));

        r.RegisterTable<MonsterEntry>(TableIds.ForLevel(TableIds.Monsters, PartyTier.Tier2))
         .Add(new("Caryatid Column", 1, 4))
         .Add(new MonsterEntry("Water Weird", 1))
         .Add(new("Lesser Flagstone Golem", 1, 4))
         .Add(new("Sandling", 1, 4))
         .Add(new("Son of Gaxx", 1, 6))
         .Add(new("Ravenous Dead", 1, 6))
         .Add(new("Mummy", 1, 4))
         .Add(new("Wight", 1, 4))
         .Add(new("Giant Ant", 5, 10))
         .Add(new("Giant Centipede", 2, 12))
         .Add(new("Gargoyle", 1, 4))
         .Add(new MonsterEntry("Specter", 1))
         .Add(new("Statue: Iron or Stone", 1, 4))
         .Add(new("Wraith", 1, 2))
         .Add(new("Swarm of Insects—Beetles", 2, 12))
         .Add(new("Ghast", 1, 4))
         .Add(new("Spectral Dead", 1, 6))
         .Add(new("Greater Barrow Guardian", 1, 2))
         .Add(new("Barrow Wight", 1, 2))
         .Add(PickFrom(TableIds.ForLevel(TableIds.Monsters, PartyTier.Tier3)));

        r.RegisterTable<MonsterEntry>(TableIds.ForLevel(TableIds.Monsters, PartyTier.Tier3))
         .Add(new MonsterEntry("Black Pudding", 1))
         .Add(new("Amber Golem (treat as Clay Golem)", 1, 2))
         .Add(new("Ogre Zombie", 2, 12))
         .Add(new("Ochre Jelly", 1, 4))
         .Add(new MonsterEntry("Vampire", 1))
         .Add(new("Ghost", 1, 4))
         .Add(new MonsterEntry("Iron Golem", 1))
         .Add(new MonsterEntry("Stone Golem", 1))
         .Add(new MonsterEntry("Banshee", 1))
         .Add(new MonsterEntry("Guardian Naga", 1))
         .Add(new("Barrow Mummy", 1, 4))
         .Add(new MonsterEntry("Gemstone Golem", 1))
         .Add(new("Runic Golem", 1, 2))
         .Add(new MonsterEntry("Rot Pudding", 1))
         .Add(new("Barrow Ghast", 1, 2))
         .Add(new MonsterEntry("Brown Pudding", 1))
         .Add(new("Steel Skeleton", 1, 4))
         .Add(new MonsterEntry("Greater Crypt Shade", 1))
         .Add(new("Crypt Knight", 3, 8))
         .Add(new("JuJu Zombie", 7, 14));
    }
}
