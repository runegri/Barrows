using Barrowmaze.Core.Content;
using Barrowmaze.Core.Generation.Steps;
using Barrowmaze.Core.Model;
using Barrowmaze.Core.Randomness;

namespace Barrowmaze.Core.Generation;

/// <summary>Runs the generation steps in order. The same content, settings and seed always give the same crypt.</summary>
public sealed class CryptGenerator(ContentRegistry content, IEnumerable<IGenerationStep> steps)
{
    private readonly IReadOnlyList<IGenerationStep> _steps = steps.ToList();

    public IReadOnlyList<IGenerationStep> Steps => _steps;

    /// <summary>The PDF's steps 1–8, with the map layout right after step 1. Insert, remove or replace steps in the list to change the procedure.</summary>
    public static List<IGenerationStep> DefaultSteps() =>
    [
        new LevelStep(),
        new GeomorphStep(),
        new LayoutStep(),
        new ConditionStep(),
        new DoorStep(),
        new EntranceFeatureStep(),
        new ContentsStep(),
        new MonsterStep(),
        new GraveGoodsStep(),
        new TrapStep(),
    ];

    public static CryptGenerator CreateDefault(ContentRegistry content) => new(content, DefaultSteps());

    public Crypt Generate(GenerationSettings? settings = null)
    {
        settings ??= new GenerationSettings();
        settings.Validate();
        var seed = string.IsNullOrWhiteSpace(settings.Seed) ? NewSeed() : settings.Seed.Trim();
        var crypt = new Crypt { Seed = seed };
        var context = new GenerationContext(content, settings, crypt, SeededRng.FromText(seed));

        foreach (var step in _steps)
            step.Execute(context);

        return crypt;
    }

    /// <summary>A short, readable seed like "K7QM-2XPA".</summary>
    public static string NewSeed()
    {
        return Random.Shared.NextInteger<Int32>().ToString();
    }
}
