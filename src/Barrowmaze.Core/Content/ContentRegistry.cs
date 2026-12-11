using Barrowmaze.Core.Tables;

namespace Barrowmaze.Core.Content;

/// <summary>All content known to the generator, looked up by id.</summary>
public sealed class ContentRegistry
{
    private readonly Dictionary<string, ITable> _tables = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<ITable> Tables => _tables.Values;

    /// <summary>Builds a registry from content packs, in order.</summary>
    public static ContentRegistry From(params IEnumerable<IContentPack> packs)
    {
        var registry = new ContentRegistry();
        foreach (var pack in packs) pack.Register(registry);
        return registry;
    }

    /// <summary>Creates a new table. Throws if the id is taken; use <see cref="Extend{T}"/> to add to an existing one.</summary>
    public void RegisterTable<T>(string id, IEnumerable<T> items)
    {
        var table = RegisterTable<T>(id);

        foreach (var item in items)
        {
            table.Add(item);
        }
    }
    
    /// <summary>Creates a new table. Throws if the id is taken; use <see cref="Extend{T}"/> to add to an existing one.</summary>
    public RandomTable<T> RegisterTable<T>(string id)
    {
        var table = new RandomTable<T>(id);
        if (!_tables.TryAdd(id, table))
            throw new InvalidOperationException($"Table '{id}' is already registered. Use Extend<{typeof(T).Name}>(\"{id}\") to add entries.");

        return table;
    }

    /// <summary>Returns an existing table so a later pack can add entries, or call Clear() and redefine it.</summary>
    public RandomTable<T> Extend<T>(string id) => Get<T>(id);

    public bool Contains(string id) => _tables.ContainsKey(id);

    public ITable Get(string id) =>
        _tables.TryGetValue(id, out var table)
            ? table
            : throw new KeyNotFoundException($"No table with id '{id}'.");

    public RandomTable<T> Get<T>(string id) =>
        Get(id) as RandomTable<T>
            ?? throw new InvalidOperationException($"Table '{id}' holds {Get(id).ValueType.Name}, not {typeof(T).Name}.");
}
