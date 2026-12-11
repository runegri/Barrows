using System.Text.RegularExpressions;
using Barrowmaze.Core.Content;

namespace Barrowmaze.Core.Tables;

/// <summary>
/// Fills placeholders in table text:
/// <list type="bullet">
/// <item><c>{2-40}</c> a number between 2 and 40.</item>
/// <item><c>{table-id}</c> a pick from that table.</item>
/// <item><c>{table-id@level}</c> a pick from the table for the crypt's level band, e.g. "monsters-4-6".</item>
/// </list>
/// Picked text is expanded again, so tables can nest.
/// </summary>
public sealed partial class TextExpander(TablePicker picker, PartyTier level)
{
    private const int MaxDepth = 8;

    [GeneratedRegex(@"\{(?<body>[^{}]+)\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"^(?<min>\d+)-(?<max>\d+)$")]
    private static partial Regex NumberRange();

    public string Expand(string text) => Expand(text, 0);

    private string Expand(string text, int depth)
    {
        if (depth > MaxDepth || !text.Contains('{')) return text;

        return Placeholder().Replace(text, match =>
        {
            var body = match.Groups["body"].Value.Trim();
            var range = NumberRange().Match(body);
            if (range.Success)
                return picker.Rng.Between(int.Parse(range.Groups["min"].Value), int.Parse(range.Groups["max"].Value)).ToString();

            var tableId = ResolveTableId(body, level);
            var value = picker.Registry.Get(tableId).PickValue(picker)?.ToString() ?? "";
            return Expand(value, depth + 1);
        });
    }

    /// <summary>Table ids referenced by placeholders in a text (for validation). Level tables are returned for every band.</summary>
    public static IEnumerable<string> ReferencedTables(string text)
    {
        foreach (Match match in Placeholder().Matches(text))
        {
            var body = match.Groups["body"].Value.Trim();
            if (NumberRange().IsMatch(body)) continue;
            if (body.EndsWith("@level", StringComparison.Ordinal))
            {
                foreach (var band in Enum.GetValues<PartyTier>())
                    yield return ResolveTableId(body, band);
            }
            else yield return body;
        }
    }

    private static string ResolveTableId(string body, PartyTier level) =>
        body.EndsWith("@level", StringComparison.Ordinal)
            ? TableIds.ForLevel(body[..^"@level".Length], level)
            : body;
}
