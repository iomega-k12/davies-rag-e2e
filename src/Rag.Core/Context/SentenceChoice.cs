using System.ComponentModel;

namespace Rag.Core.Context;

/// <summary>What the model returns when it shortens chunks: numbers only, so it can't change a sentence.</summary>
public sealed record SentenceChoice([property: Description("The numbers of the sentences to keep")] int[] Keep);
