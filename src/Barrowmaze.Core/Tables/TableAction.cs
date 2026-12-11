namespace Barrowmaze.Core.Tables;

/// <summary>What happens when an entry is picked instead of (or in addition to) returning a value.</summary>
public abstract record TableAction;

/// <summary>Pick from another table with the same value type, e.g. "Roll on Levels 4–6".</summary>
public sealed record PickFromAction(string TableId) : TableAction
{
    public override string ToString() => $"pick from '{TableId}'";
}

/// <summary>Pick again from the same table. Entries with this action are skipped on the repeat pick.</summary>
public sealed record PickAgainAction : TableAction
{
    public override string ToString() => "pick again";
}

/// <summary>Helpers for content files: <c>using static Barrowmaze.Core.Tables.TableActions;</c>.</summary>
public static class TableActions
{
    public static TableAction PickFrom(string tableId) => new PickFromAction(tableId);
    public static TableAction PickAgain { get; } = new PickAgainAction();
}
