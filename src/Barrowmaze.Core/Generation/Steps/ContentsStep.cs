using Barrowmaze.Core.Content;
using Barrowmaze.Core.Model;

namespace Barrowmaze.Core.Generation.Steps;

/// <summary>
/// Step 5: contents of each chamber. "Plundered" is only kept for the entrance; then each later
/// chamber is plundered with a 4-in-6 chance and the occupants are picked once.
/// </summary>
public sealed class ContentsStep : IGenerationStep
{
    public const double ChamberPlunderedChance = 4.0 / 6.0;

    public string Name => "Step 5: Contents";

    public void Execute(GenerationContext context)
    {
        var crypt = context.Crypt;
        foreach (var chamber in crypt.Chambers)
        {
            if (crypt.Plundered && context.Rng.Chance(ChamberPlunderedChance))
            {
                chamber.Plundered = true;
                continue;
            }

            var contents = chamber.IsEntrance
                ? context.Pick<ContentsEntry>(TableIds.CryptContents)
                : context.Picker.Pick<ContentsEntry>(TableIds.CryptContents, c => c.Special != ContentsSpecial.Plundered);
            chamber.Contents = contents;

            switch (contents.Special)
            {
                case ContentsSpecial.Plundered:
                    crypt.Plundered = true;
                    chamber.Plundered = true;
                    crypt.PlunderedOccupants = context.Expand(context.Pick<string>(TableIds.PlunderedOccupants));
                    continue;
                case ContentsSpecial.UniqueFeature:
                    EntranceFeatureStep.AddFeature(context, chamber);
                    break;
            }

            chamber.NeedsMonster |= contents.Monster;
            chamber.NeedsTrap |= contents.Trap;
            if (contents.HasTreasure) chamber.PendingGoods.Add(new GoodsLink());
        }
    }
}
