using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Microsoft.ML.Tokenizers;
using Rag.Core.Search;

namespace Rag.Core.Reranking;

/// <summary>Reads the question and a text together and says how well they fit. It runs on this computer, without any service.</summary>
public sealed class CrossEncoderReranker : IReranker, IDisposable
{
    /// <summary>The model can't read more at once: question, text and 3 markers.</summary>
    private const int WindowTokens = 512;

    /// <summary>A question longer than this is cut, so that enough room is left for the text.</summary>
    private const int QuestionTokens = 128;

    /// <summary>The parts of a long text overlap, so that a sentence on the border is complete in one of them.</summary>
    private const int OverlapTokens = 64;

    private readonly InferenceSession _session;
    private readonly BertTokenizer _tokenizer;

    public CrossEncoderReranker(RerankerModel model)
    {
        // Several texts are scored at the same time, each on one thread.
        using var options = new SessionOptions { IntraOpNumThreads = 1, InterOpNumThreads = 1 };
        _session = new InferenceSession(model.Weights, options);
        _tokenizer = BertTokenizer.Create(model.Vocabulary);
    }

    public IReadOnlyList<SearchResult> Rerank(string question, IReadOnlyList<SearchResult> results, CancellationToken cancel = default)
    {
        // Title and heading often hold words that the text itself leaves out, such as the product.
        var scores = Score(question, [.. results.Select(result => $"{result.Title}\n{result.Section}\n{result.Text}")], cancel);
        return [.. results.Zip(scores, (result, score) => result with { Score = score }).OrderByDescending(result => result.Score)];
    }

    /// <summary>Higher is better, but only for the same question. The numbers aren't percentages.</summary>
    internal IReadOnlyList<float> Score(string question, IReadOnlyList<string> texts, CancellationToken cancel = default)
    {
        var questionIds = Encode(question).Take(QuestionTokens).ToArray();
        var room = WindowTokens - questionIds.Length - 3;
        var parts = texts.SelectMany((text, index) => Split(Encode(text), room).Select(ids => (Index: index, Ids: ids))).ToList();

        // One by one and not as a batch: this model rounds its numbers, and in a batch the texts would change each other's scores.
        var scores = new float[parts.Count];
        var limits = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2), CancellationToken = cancel };
        Parallel.For(0, parts.Count, limits, i => scores[i] = Run(questionIds, parts[i].Ids));

        // The best part counts. One right paragraph is enough.
        return [.. parts.Zip(scores).GroupBy(part => part.First.Index).OrderBy(text => text.Key).Select(text => text.Max(part => part.Second))];
    }

    /// <summary>Never returns nothing, so that an empty text gets a score too.</summary>
    internal static IEnumerable<int[]> Split(int[] ids, int room)
    {
        for (var start = 0; ; start += room - OverlapTokens)
        {
            yield return ids[start..Math.Min(start + room, ids.Length)];
            if (start + room >= ids.Length)
                yield break;
        }
    }

    public void Dispose() => _session.Dispose();

    private int[] Encode(string text) => [.. _tokenizer.EncodeToIds(text, addSpecialTokens: false)];

    /// <summary>Builds [CLS] question [SEP] text [SEP]. The types tell the model which part is which.</summary>
    private float Run(int[] question, int[] text)
    {
        long[] ids = [_tokenizer.ClassificationTokenId, .. question, _tokenizer.SeparatorTokenId, .. text, _tokenizer.SeparatorTokenId];
        var mask = new long[ids.Length];
        Array.Fill(mask, 1);
        var types = new long[ids.Length];
        Array.Fill(types, 1, question.Length + 2, text.Length + 1);

        int[] shape = [1, ids.Length];
        using var output = _session.Run(
        [
            NamedOnnxValue.CreateFromTensor("input_ids", new DenseTensor<long>(ids, shape)),
            NamedOnnxValue.CreateFromTensor("attention_mask", new DenseTensor<long>(mask, shape)),
            NamedOnnxValue.CreateFromTensor("token_type_ids", new DenseTensor<long>(types, shape)),
        ]);
        return output[0].AsEnumerable<float>().First();
    }
}
