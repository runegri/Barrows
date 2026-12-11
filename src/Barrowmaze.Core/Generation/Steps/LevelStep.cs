using Barrowmaze.Core.Content;

namespace Barrowmaze.Core.Generation.Steps;

/// <summary>
/// Sets the crypt's party level band: from settings, otherwise picked once (PDF step 6: 1–2, 3–4, 5–6).
/// The pick uses its own forked stream, so a chosen level and a rolled one leave the rest of the crypt the same.
/// </summary>
public sealed class LevelStep : IGenerationStep
{
    public string Name => "Party level";

    public void Execute(GenerationContext context) =>
        context.Crypt.Level = context.Settings.Tier
            ?? new Tables.TablePicker(context.Content, context.Rng.Fork("level"), context.Crypt.Log).Pick<PartyTier>(TableIds.LevelBand);
}
