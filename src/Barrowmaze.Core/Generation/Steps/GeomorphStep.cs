using Barrowmaze.Core.Content;
using Barrowmaze.Core.Geomorphs;
using Barrowmaze.Core.Model;

namespace Barrowmaze.Core.Generation.Steps;

/// <summary>Step 1: entrance geomorph, 1–4 additional chambers, a geomorph for each. Map layout comes in a later phase.</summary>
public sealed class GeomorphStep : IGenerationStep
{
    public string Name => "Step 1: Crypt geomorphs";

    public void Execute(GenerationContext context)
    {
        var crypt = context.Crypt;
        crypt.Chambers.Add(new Chamber { Number = 1, Geomorph = context.Pick<Geomorph>(TableIds.EntranceGeomorph) });

        // Own forked stream: a chosen room count and the same count rolled give the same crypt.
        int extra = context.Settings.ExtraChambers ?? context.Rng.Fork("chamber-count").Between(1, 4);
        for (int i = 0; i < extra; i++)
            crypt.Chambers.Add(new Chamber { Number = i + 2, Geomorph = context.Pick<Geomorph>(TableIds.ChamberGeomorph) });
    }
}
