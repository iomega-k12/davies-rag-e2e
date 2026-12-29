using Microsoft.Extensions.AI;
using Qdrant.Client;
using Rag.Core.Answering;
using Rag.Core.Configuration;
using Rag.Core.Context;
using Rag.Core.Embeddings;
using Rag.Core.Guardrails;
using Rag.Core.Models;
using Rag.Core.Reranking;
using Rag.Core.Routing;
using Rag.Core.Search;

namespace Rag.Cli;

/// <summary>Builds the answer service the same way for one question and for measuring.</summary>
internal static class AnswerServiceFactory
{
    /// <param name="rerank">False keeps the order of the search, to compare.</param>
    /// <param name="testDraft">Checked in place of the first draft of the model.</param>
    public static AnswerService Create(
        ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant, IChatClient model, bool rerank = true, string? testDraft = null)
    {
        var guard = ChatClientFactory.CreateGuard(settings);
        return new AnswerService(
            CreatePipeline(paths, settings, rules, qdrant, model, rerank, new InputGuard(guard), new OutputGuard(guard)),
            testDraft is null ? model : new TestDraftClient(model, testDraft));
    }

    /// <param name="input">Null answers every question.</param>
    /// <param name="output">Null shows every answer that its sources support.</param>
    public static AnswerPipeline CreatePipeline(
        ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant, IChatClient model,
        bool rerank = true, InputGuard? input = null, OutputGuard? output = null) => new(
            new SearchService(qdrant, new Embedder(settings), rules),
            new QueryPlanner(model, rules),
            rerank ? new CrossEncoderReranker(RerankerModel.Load(paths.RerankerModel)) : null,
            new ContextCompressor(model),
            input,
            new GroundingChecker(model),
            output);
}
