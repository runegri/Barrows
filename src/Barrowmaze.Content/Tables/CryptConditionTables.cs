using Barrowmaze.Core.Content;

namespace Barrowmaze.Content.Tables;

/// <summary>Step 2: Determine Crypt Condition.</summary>
public static class CryptConditionTables
{
    public static void Register(ContentRegistry r)
    {
        r.RegisterTable<string>(TableIds.CryptCondition)
         .Add("Dry", weight: 4)
         .Add("Flooded with water (ankle deep)")
         .Add("Flooded with water (knee deep)");
    }
}
