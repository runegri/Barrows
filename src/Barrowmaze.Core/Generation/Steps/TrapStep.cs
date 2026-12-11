using Barrowmaze.Core.Content;

namespace Barrowmaze.Core.Generation.Steps;

/// <summary>Step 8: a trap for every chamber that needs one.</summary>
public sealed class TrapStep : IGenerationStep
{
    public string Name => "Step 8: Traps";

    public void Execute(GenerationContext context)
    {
        foreach (var chamber in context.Crypt.Chambers.Where(c => c.NeedsTrap))
            chamber.Trap = context.Expand(context.Pick<string>(TableIds.Trap));
    }
}
