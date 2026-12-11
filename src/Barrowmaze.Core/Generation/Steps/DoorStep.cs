using Barrowmaze.Core.Content;
using Barrowmaze.Core.Model;

namespace Barrowmaze.Core.Generation.Steps;

/// <summary>Step 3: door type, 30% chance of descending stairs, and the door's state (Table 3B) unless it has none.</summary>
public sealed class DoorStep : IGenerationStep
{
    public const double StairsChance = 0.3;

    public string Name => "Step 3: Door type";

    public void Execute(GenerationContext context)
    {
        var type = context.Pick<DoorTypeEntry>(TableIds.DoorType);
        var door = context.Crypt.Door;
        door.Type = type;
        door.HasStairs = type.StairsPossible && context.Rng.Chance(StairsChance);

        if (type.HasState)
        {
            var state = context.Pick<DoorStateEntry>(TableIds.DoorState);
            door.State = state.ShowsSeal ? $"{state.Name} ({type.Seal})" : state.Name;
        }
    }
}
