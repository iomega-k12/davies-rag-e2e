using Microsoft.ML.Tokenizers;

namespace Rag.Core.Context;

/// <summary>Counts tokens the way OpenAI's models do, on this computer.</summary>
public static class TokenCounter
{
    private static readonly Tokenizer Tokenizer = TiktokenTokenizer.CreateForEncoding("o200k_base");

    public static int Count(string text) => Tokenizer.CountTokens(text);
}
