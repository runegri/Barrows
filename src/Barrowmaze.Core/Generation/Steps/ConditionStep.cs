using Barrowmaze.Core.Content;

namespace Barrowmaze.Core.Generation.Steps;

/// <summary>Step 2: crypt condition.</summary>
public sealed class ConditionStep : IGenerationStep
{
    public string Name => "Step 2: Crypt condition";

    public void Execute(GenerationContext context) =>
        context.Crypt.Condition = context.Pick<string>(TableIds.CryptCondition);
}
