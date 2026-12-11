using System.Runtime.CompilerServices;
using Barrowmaze.Core.Randomness;

namespace Barrowmaze.Core.Tables;

/// <summary>
/// A weighted random table. Weights replace the PDF's die ranges:
/// "1–4 Dry" on a d6 becomes <c>.Add("Dry", weight: 4)</c>.
/// </summary>
public sealed class RandomTable<T> : ITable
{
    private readonly List<TableEntry<T>> _entries = [];

    public RandomTable(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
    }

    public string Id { get; }
    public Type ValueType => typeof(T);
    public IReadOnlyList<TableEntry<T>> Entries => _entries;
    public int Count => _entries.Count;
    public int TotalWeight => _entries.Sum(e => e.Weight);
    public IEnumerable<(TableAction? Action, int Weight)> Rows => _entries.Select(e => (e.Action, e.Weight));
    public IEnumerable<string> ValueTexts => _entries.Where(e => e.Action is null).Select(e => e.Value?.ToString() ?? "");

    public object? PickValue(TablePicker picker) => picker.Pick<T>(Id);

    /// <summary>Adds a value. Returns the table so calls can be chained.</summary>
    /// <remarks>Priority lets content files write <c>.Add(new("Skeleton", 1, 8))</c> without naming the type.</remarks>
    [OverloadResolutionPriority(1)]
    public RandomTable<T> Add(T value, int weight = 1)
    {
        _entries.Add(new TableEntry<T>(value, null, weight));
        return this;
    }

    /// <summary>Adds an action, e.g. <c>PickFrom("monsters-4-6")</c> or <c>PickAgain</c>.</summary>
    public RandomTable<T> Add(TableAction action, int weight = 1)
    {
        ArgumentNullException.ThrowIfNull(action);
        _entries.Add(new TableEntry<T>(default, action, weight));
        return this;
    }

    /// <summary>Removes all entries, so a content pack can redefine a table completely.</summary>
    public RandomTable<T> Clear()
    {
        _entries.Clear();
        return this;
    }

    /// <summary>Picks one raw entry by weight. Use <see cref="TablePicker"/> to resolve actions.</summary>
    public TableEntry<T> PickEntry(IRng rng, Func<TableEntry<T>, bool>? include = null)
    {
        var candidates = include is null ? _entries : _entries.Where(include).ToList();
        int total = candidates.Sum(e => e.Weight);
        if (total == 0)
            throw new InvalidOperationException($"Table '{Id}' has no entries to pick from.");

        int roll = rng.Next(total);
        foreach (var entry in candidates)
        {
            if (roll < entry.Weight) return entry;
            roll -= entry.Weight;
        }
        throw new InvalidOperationException("Unreachable: weights did not sum up.");
    }
}
