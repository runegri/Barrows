namespace Barrowmaze.Core.Content;

/// <summary>A set of tables (and later geomorphs) registered in code. Packs run in order; later packs can extend earlier ones.</summary>
public interface IContentPack
{
    string Name { get; }
    void Register(ContentRegistry registry);
}
