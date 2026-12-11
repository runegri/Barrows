namespace Barrowmaze.Core.Tables;

/// <summary>One step in the log: which table was used and what came out.</summary>
public sealed record PickRecord(string TableId, string Result);

/// <summary>Every pick made while generating a crypt, in order. Shown on the worksheet.</summary>
public sealed class PickLog
{
    private readonly List<PickRecord> _records = [];

    public IReadOnlyList<PickRecord> Records => _records;

    public void Add(string tableId, string result) => _records.Add(new PickRecord(tableId, result));
}
