namespace Barrowmaze.Core.Tables;

/// <summary>One row of a random table: a value or an action, with a relative weight.</summary>
public sealed class TableEntry<T>
{
    internal TableEntry(T? value, TableAction? action, int weight)
    {
        if (weight <= 0)
            throw new ArgumentOutOfRangeException(nameof(weight), "Weight must be positive.");
        Value = value;
        Action = action;
        Weight = weight;
    }

    public T? Value { get; }
    public TableAction? Action { get; }
    public int Weight { get; }

    public override string ToString() => Action?.ToString() ?? Value?.ToString() ?? "(empty)";
}
