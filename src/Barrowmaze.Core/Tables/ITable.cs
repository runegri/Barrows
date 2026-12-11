namespace Barrowmaze.Core.Tables;

/// <summary>Non-generic view of a table, used by the registry and the validator.</summary>
public interface ITable
{
    string Id { get; }
    Type ValueType { get; }
    int Count { get; }
    int TotalWeight { get; }
    IEnumerable<(TableAction? Action, int Weight)> Rows { get; }

    /// <summary>Text of every value entry, used by the validator to check placeholders.</summary>
    IEnumerable<string> ValueTexts { get; }

    /// <summary>Picks a value without knowing its type (used by text placeholders).</summary>
    object? PickValue(TablePicker picker);
}
