using Barrowmaze.Core.Content;
using Barrowmaze.Core.Model;

namespace Barrowmaze.Core.Generation.Steps;

/// <summary>Step 4: the entrance's feature.</summary>
public sealed class EntranceFeatureStep : IGenerationStep
{
    public string Name => "Step 4: Entrance feature";

    public void Execute(GenerationContext context) => AddFeature(context, context.Crypt.Entrance);

    /// <summary>Picks a feature for a chamber and queues its grave goods. Also used for "Unique Feature" in step 5.</summary>
    public static void AddFeature(GenerationContext context, Chamber chamber)
    {
        var entry = context.Pick<FeatureEntry>(TableIds.EntranceFeature);
        chamber.Feature = entry with { Text = context.Expand(entry.Text) };

        if (entry.GraveGoods is { } goods && context.Rng.Chance(goods.Chance))
            chamber.PendingGoods.Add(goods);
    }
}
