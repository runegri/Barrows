using Barrowmaze.Core.Content;
using Barrowmaze.Core.Model;

namespace Barrowmaze.Content.Tables;

/// <summary>Step 5: Crypt Contents, and Plundered Crypt: Occupants.</summary>
public static class ContentsTables
{
    public static void Register(ContentRegistry r)
    {
        r.RegisterTable<ContentsEntry>(TableIds.CryptContents)
         .Add(new("Empty"))
         .Add(new("Empty but with treasure", HasTreasure: true))
         .Add(new("Empty with Trap", Trap: true), weight: 2)
         .Add(new("Empty with Trap and treasure", Trap: true, HasTreasure: true), weight: 2)
         .Add(new("Monster with Trap and treasure", Monster: true, Trap: true, HasTreasure: true))
         .Add(new("Monster", Monster: true))
         .Add(new("Monster and treasure", Monster: true, HasTreasure: true), weight: 2)
         .Add(new("Unique Feature", Special: ContentsSpecial.UniqueFeature))
         .Add(new("Plundered Crypt", Special: ContentsSpecial.Plundered));

        r.RegisterTable<string>(TableIds.PlunderedOccupants)
         .Add("Empty", weight: 4)
         .Add("Tomb-Robbers ({6-12})")
         .Add("Acolytes of Orcus ({5-10})")
         .Add("Necromancers of Set ({5-10})")
         .Add("Random monster that wandered in: {monsters@level}");
    }
}
