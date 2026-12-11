namespace Barrowmaze.Core.Generation;

/// <summary>One step of the PDF procedure. Steps run in order and read/write the context's crypt.</summary>
public interface IGenerationStep
{
    string Name { get; }
    void Execute(GenerationContext context);
}
