using Barrowmaze.Core.Content;
using Barrowmaze.Core.Model;
using Barrowmaze.Core.Randomness;
using Barrowmaze.Core.Tables;

namespace Barrowmaze.Core.Generation;

/// <summary>Everything a step needs: content, randomness, settings and the crypt being built.</summary>
public sealed class GenerationContext
{
    public GenerationContext(ContentRegistry content, GenerationSettings settings, Crypt crypt, IRng rng)
    {
        Content = content;
        Settings = settings;
        Crypt = crypt;
        Rng = rng;
        Picker = new TablePicker(content, rng, crypt.Log);
    }

    public ContentRegistry Content { get; }
    public GenerationSettings Settings { get; }
    public Crypt Crypt { get; }
    public IRng Rng { get; }
    public TablePicker Picker { get; }

    public T Pick<T>(string tableId) => Picker.Pick<T>(tableId);

    public T PickForLevel<T>(string baseId) => Picker.Pick<T>(TableIds.ForLevel(baseId, Crypt.Level));

    /// <summary>Fills placeholders like {2-40} or {magic-weapon} using the crypt's level band.</summary>
    public string Expand(string text) => new TextExpander(Picker, Crypt.Level).Expand(text);
}
