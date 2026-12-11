using Barrowmaze.Core.Tables;

namespace Barrowmaze.Core.Content;

/// <summary>Checks content for mistakes that would otherwise only show up while generating.</summary>
public static class ContentValidator
{
    public static IReadOnlyList<string> Validate(ContentRegistry registry)
    {
        var errors = new List<string>();

        foreach (var table in registry.Tables)
        {
            if (table.Count == 0)
                errors.Add($"Table '{table.Id}' is empty.");

            var rows = table.Rows.ToList();
            if (rows.Count > 0 && rows.All(r => r.Action is PickAgainAction))
                errors.Add($"Table '{table.Id}' only contains PickAgain entries.");

            foreach (var (action, _) in rows)
            {
                if (action is not PickFromAction pickFrom) continue;

                if (!registry.Contains(pickFrom.TableId))
                    errors.Add($"Table '{table.Id}' links to missing table '{pickFrom.TableId}'.");
                else if (registry.Get(pickFrom.TableId).ValueType != table.ValueType)
                    errors.Add($"Table '{table.Id}' ({table.ValueType.Name}) links to '{pickFrom.TableId}' ({registry.Get(pickFrom.TableId).ValueType.Name}); types must match.");
            }
        }

        foreach (var table in registry.Tables)
            foreach (var text in table.ValueTexts)
                foreach (var referenced in TextExpander.ReferencedTables(text))
                    if (!registry.Contains(referenced))
                        errors.Add($"Table '{table.Id}' text \"{text}\" uses missing table '{referenced}'.");

        errors.AddRange(FindCycles(registry));
        return errors;
    }

    /// <summary>A cycle is only a problem when every entry of every table in it is a link (no value can ever come out).</summary>
    private static IEnumerable<string> FindCycles(ContentRegistry registry)
    {
        foreach (var table in registry.Tables)
        {
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var current = table;
            while (current.Count > 0 && current.Rows.All(r => r.Action is PickFromAction or PickAgainAction))
            {
                if (!visited.Add(current.Id))
                {
                    yield return $"Table '{table.Id}' can never produce a value: links loop through '{current.Id}'.";
                    break;
                }
                var next = current.Rows.Select(r => r.Action).OfType<PickFromAction>().FirstOrDefault();
                if (next is null || !registry.Contains(next.TableId)) break;
                current = registry.Get(next.TableId);
            }
        }
    }
}
