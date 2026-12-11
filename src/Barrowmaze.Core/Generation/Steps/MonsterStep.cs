using Barrowmaze.Core.Content;
using Barrowmaze.Core.Model;

namespace Barrowmaze.Core.Generation.Steps;

/// <summary>Step 6: a monster for every chamber that needs one, from the crypt's level band.</summary>
public sealed class MonsterStep : IGenerationStep
{
    public string Name => "Step 6: Monsters";

    public void Execute(GenerationContext context)
    {
        foreach (var chamber in context.Crypt.Chambers.Where(c => c.NeedsMonster))
        {
            var entry = context.PickForLevel<MonsterEntry>(TableIds.Monsters);
            chamber.Monster = new MonsterResult(entry, entry.Count?.Pick(context.Rng));
        }
    }
}
