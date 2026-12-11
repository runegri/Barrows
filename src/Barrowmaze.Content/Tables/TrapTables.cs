using Barrowmaze.Core.Content;
using static Barrowmaze.Core.Tables.TableActions;

namespace Barrowmaze.Content.Tables;

/// <summary>Step 8: Trap Type, then its sub-table. Damage notes are kept as written for the GM.</summary>
public static class TrapTables
{
    public static void Register(ContentRegistry r)
    {
        r.RegisterTable<string>(TableIds.Trap)
         .Add(PickFrom("trap-pit"))
         .Add(PickFrom("trap-melee"))
         .Add(PickFrom("trap-ranged"))
         .Add(PickFrom("trap-gas"))
         .Add(PickFrom("trap-magical"))
         .Add(PickFrom("trap-curse"));

        r.RegisterTable<string>("trap-pit")
         .Add("Pit: 10' deep (1d6 damage)")
         .Add("Pit: 20' deep with spikes (2d6 falling damage + 1d6 for spikes)")
         .Add("Pit: 30' deep with spikes, locks shut (3d6 falling damage + 1d6 for spikes)")
         .Add("Pit: 20' deep with spikes and Amber Mold (2d6 falling damage + 1d6 for spikes)");

        r.RegisterTable<string>("trap-melee")
         .Add("Melee: Pendulum Blade (2d6 damage, DC 14 Dex save for half)")
         .Add("Melee: Floor Spears (1d6 damage, no save)")
         .Add("Melee: Swinging Ball (2d6 damage, DC 14 Dex save for half)")
         .Add("Melee: Clockwork {clockwork-construct}");

        r.RegisterTable<string>("clockwork-construct")
         .Add("Cobra")
         .Add("Scorpion");

        // The trap makes an attack roll at +6; no effect on a miss.
        r.RegisterTable<string>("trap-ranged")
         .Add("Ranged (+6 to hit): Poison Darts (1d6 damage, DC 14 Con save or die)")
         .Add("Ranged (+6 to hit): Crossbow Bolt (1d6 damage)")
         .Add("Ranged (+6 to hit): Poisoned Arrows (1d6 damage, DC 14 Con save or take an additional 1d6)")
         .Add("Ranged (+6 to hit): Poison Needles (1d4 damage, DC 14 Con save or die)");

        r.RegisterTable<string>("trap-gas")
         .Add("Gas: Poison (1d6 damage per round, lasts 1d6 rounds, DC 14 Con save for half)")
         .Add("Gas: Paralytic (DC 14 Con save or paralyzed for 10 minutes; roll for random monsters)")
         .Add("Gas: Sleeping (DC 14 Con save or unconscious for 10 minutes, ends if damaged; roll for random monsters)")
         .Add("Gas: Laughing (DC 14 Con save or laughing hysterically for 10 minutes; roll for random monsters)");

        r.RegisterTable<string>("trap-magical")
         .Add("Magical: Warded with lightning (DC 14 Dex save or 3d10 damage, half on save)")
         .Add("Magical: Warded with fire (DC 14 Dex save or 5d6 damage, half on save)")
         .Add("Magical: Polymorph (DC 14 Wis save or polymorphed into a {polymorph-animal})")
         .Add("Magical: Wall of Stone covers crypt entrance/exit");

        r.RegisterTable<string>("polymorph-animal")
         .Add("Goat")
         .Add("Frog")
         .Add("Snake")
         .Add("Donkey");

        r.RegisterTable<string>("trap-curse")
         .Add("Curse: Blindness (until Remove Curse is cast)")
         .Add("Curse: Feeblemind (until Dispel Magic and Remove Curse are cast)")
         .Add("Curse: Insanity (until Remove Curse is cast)")
         .Add("Curse: Mummy Rot (until Remove Curse is cast)");
    }
}
