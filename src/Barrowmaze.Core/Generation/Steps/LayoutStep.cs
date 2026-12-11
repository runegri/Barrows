using Barrowmaze.Core.Layout;

namespace Barrowmaze.Core.Generation.Steps;

/// <summary>
/// Places every chamber's geomorph on one map. Uses its own forked random source, so changing the layout
/// never changes what the other steps pick for a seed.
/// </summary>
public sealed class LayoutStep : IGenerationStep
{
    public string Name => "Map layout";

    public void Execute(GenerationContext context)
    {
        var crypt = context.Crypt;
        crypt.Layout = LayoutEngine.Layout(
            crypt.Chambers.Select(c => (c.Number, c.Geomorph)).ToList(),
            context.Rng.Fork("layout"),
            crypt.Seed);

        // Burial alcove or rubble in unused arm ends: its own stream, so it never moves a tile or changes a pick.
        crypt.Layout.FurnishArmEnds(context.Rng.Fork("arm-ends"));

        // Which end of each passage its door is at, which doors are secret and which secret doors an alcove hides:
        // own streams too.
        crypt.Layout.FurnishDoors(context.Rng.Fork("door-placement"), context.Rng.Fork("secret-doors"), context.Rng.Fork("hiding-alcoves"));
    }
}
