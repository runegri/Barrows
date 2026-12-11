using Barrowmaze.Core.Content;
using Barrowmaze.Core.Geomorphs;

namespace Barrowmaze.Content.Geomorphs;

/// <summary>Step 1: Table 1 (Crypt Entrance) and Table 2 (Crypt Chambers), one entry per geomorph (d8).</summary>
public static class GeomorphTables
{
    public static void Register(ContentRegistry registry)
    {
        registry.RegisterTable(TableIds.EntranceGeomorph, EntranceGeomorphs.All); 
        registry.RegisterTable(TableIds.ChamberGeomorph, ChamberGeomorphs.All);
    }
}
