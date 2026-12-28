namespace Rag.Core.Generation;

/// <summary>Writes text from instructions. Tests replace it with a fake, so they never call Azure.</summary>
public interface ITextGenerator
{
    Task<string> GenerateAsync(string instructions, string request);
}
