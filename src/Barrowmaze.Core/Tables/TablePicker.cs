using Barrowmaze.Core.Content;
using Barrowmaze.Core.Randomness;

namespace Barrowmaze.Core.Tables;

/// <summary>Picks from tables in a registry and resolves PickFrom / PickAgain actions.</summary>
public sealed class TablePicker(ContentRegistry registry, IRng rng, PickLog? log = null)
{
    private const int MaxDepth = 32;

    public ContentRegistry Registry => registry;
    public IRng Rng => rng;
    public PickLog? Log => log;

    public T Pick<T>(string tableId) => Pick<T>(tableId, where: null, depth: 0);

    /// <summary>Picks only among values that match <paramref name="where"/> (actions are always kept).</summary>
    public T Pick<T>(string tableId, Func<T, bool> where) => Pick(tableId, where, depth: 0);

    private T Pick<T>(string tableId, Func<T, bool>? where, int depth)
    {
        if (depth > MaxDepth)
            throw new InvalidOperationException($"Table links nested deeper than {MaxDepth} at '{tableId}'. Check for a PickFrom cycle.");

        var table = registry.Get<T>(tableId);
        Func<TableEntry<T>, bool>? include = where is null ? null : e => e.Action is not null || where(e.Value!);
        var entry = table.PickEntry(rng, include);

        if (entry.Action is PickAgainAction)
        {
            log?.Add(tableId, entry.ToString());
            entry = table.PickEntry(rng, e => e.Action is not PickAgainAction && (include?.Invoke(e) ?? true));
        }

        switch (entry.Action)
        {
            case PickFromAction pickFrom:
                log?.Add(tableId, entry.ToString());
                return Pick(pickFrom.TableId, where, depth + 1);
            case null:
                log?.Add(tableId, entry.ToString());
                return entry.Value!;
            default:
                throw new NotSupportedException($"Unknown table action {entry.Action.GetType().Name}.");
        }
    }
}
