using Barrowmaze.Content.Geomorphs;
using Barrowmaze.Content.Tables;
using Barrowmaze.Core.Content;

namespace Barrowmaze.Content;

/// <summary>The content from the PDF. Add a new table file and call its Register method here.</summary>
public sealed class CoreContent : IContentPack
{
    public string Name => "Barrow Mound Random Crypt Generator";

    public void Register(ContentRegistry registry)
    {
        GeomorphTables.Register(registry);
        CryptConditionTables.Register(registry);
        DoorTables.Register(registry);
        EntranceFeatureTables.Register(registry);
        ContentsTables.Register(registry);
        MonsterTables.Register(registry);
        GraveGoodsTables.Register(registry);
        TrapTables.Register(registry);
    }

    /// <summary>Registry with the PDF content, ready to use.</summary>
    public static ContentRegistry CreateRegistry() => ContentRegistry.From(new CoreContent());
}
