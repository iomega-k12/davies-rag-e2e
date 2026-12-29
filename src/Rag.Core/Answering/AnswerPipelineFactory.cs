using Microsoft.Extensions.AI;
using Qdrant.Client;
using Rag.Core.Caching;
using Rag.Core.Configuration;
using Rag.Core.Context;
using Rag.Core.Embeddings;
using Rag.Core.Federation;
using Rag.Core.Guardrails;
using Rag.Core.Reranking;
using Rag.Core.Routing;
using Rag.Core.Search;
using Rag.Core.Storage;
using Rag.Core.StructuredData;
using Rag.Core.WebSearch;

namespace Rag.Core.Answering;

/// <summary>Builds the pipeline the same way for the command line, for measuring and for the API.</summary>
public static class AnswerPipelineFactory
{
    /// <param name="rerank">False keeps the order of the search, to compare.</param>
    /// <param name="input">Null answers every question.</param>
    /// <param name="output">Null shows every answer that its sources support.</param>
    /// <param name="cache">Null writes every answer anew.</param>
    /// <param name="database">Null uses the one in the settings.</param>
    /// <param name="web">Null switches online search off, so that measuring never costs a search by accident.</param>
    /// <param name="hasTools">True if the writer has tools for weather, time and preferences.</param>
    public static AnswerPipeline Create(
        ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant, IChatClient model,
        bool rerank = true, InputGuard? input = null, OutputGuard? output = null, AnswerCache? cache = null,
        ICustomerDatabase? database = null, IWebSearch? web = null, bool hasTools = false) => new(
            new SearchService(qdrant, new Embedder(settings), rules),
            new QueryPlanner(model, rules, hasDatabase: true, hasTools),
            rerank ? new CrossEncoderReranker(RerankerModel.Load(paths.RerankerModel)) : null,
            new ContextCompressor(model),
            input,
            new GroundingChecker(model),
            output,
            cache,
            new StructuredDataSource(database ?? new SqlServerDatabase(settings), new DatabaseRequestWriter(model)),
            new WebSource(web, new WebQueryWriter(model)),
            new SufficiencyChecker(model));

    public static AnswerCache CreateCache(Settings settings, FolderRules rules, QdrantClient qdrant, IChatClient model, ISemanticCache cache) => new(
        cache, new Embedder(settings), new SameQuestionChecker(model), new DocumentFingerprint(qdrant, rules),
        $"{settings.ChatDeployment}, {settings.GuardDeployment}, {settings.EmbeddingDeployment}");

    /// <returns>Null if .env holds no key. Then online search is switched off.</returns>
    public static SerperClient? CreateWebSearch(Settings settings) => settings.SerperApiKey is { } key ? new SerperClient(key) : null;
}
