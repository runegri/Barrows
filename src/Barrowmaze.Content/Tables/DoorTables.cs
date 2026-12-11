using Barrowmaze.Core.Content;
using Barrowmaze.Core.Model;

namespace Barrowmaze.Content.Tables;

/// <summary>Step 3: Crypt Door Type, and Table 3B: Crypt Door Is…</summary>
public static class DoorTables
{
    public static void Register(ContentRegistry r)
    {
        // Seal: what "Sealed" means for this door. Null = no state roll (portcullis).
        r.RegisterTable<DoorTypeEntry>(TableIds.DoorType)
         .Add(new("Stone", Seal: "wax"), weight: 2)
         .Add(new("Wood", Seal: "rope with seal"))
         .Add(new("Wood reinforced with iron", Seal: "rope with seal"))
         .Add(new("Bronze", Seal: "rope with seal"))
         .Add(new("Archway with portcullis", Seal: null, StairsPossible: false,
                  Note: "Requires 6 PCs to raise and hold without appropriate equipment (i.e. 6 foot prybar, etc)."));

        // Sealed: the door type's seal is added, e.g. "Sealed (wax)".
        r.RegisterTable<DoorStateEntry>(TableIds.DoorState)
         .Add(new("Locked"), weight: 2)
         .Add(new("Sealed", ShowsSeal: true), weight: 2)
         .Add(new("Closed"))
         .Add(new("Ajar"));
    }
}
