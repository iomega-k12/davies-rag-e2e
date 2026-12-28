using Rag.Core.Generation;

namespace Rag.Tests;

/// <summary>Stands in for the LLM and counts how often it is called.</summary>
internal sealed class FakeTextGenerator(string answer) : ITextGenerator
{
    private int _calls;

    public int Calls => _calls;

    public Task<string> GenerateAsync(string instructions, string request)
    {
        Interlocked.Increment(ref _calls);
        return Task.FromResult(answer);
    }
}
