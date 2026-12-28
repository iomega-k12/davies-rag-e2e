using Microsoft.Extensions.AI;
using Qdrant.Client;
using Rag.Core.Answering;
using Rag.Core.Configuration;
using Rag.Core.Context;
using Rag.Core.Embeddings;
using Rag.Core.Reranking;
using Rag.Core.Routing;
using Rag.Core.Search;

namespace Rag.Cli;

/// <summary>Builds the answer service the same way for one question and for measuring.</summary>
internal static class AnswerServiceFactory
{
    /// <param name="rerank">False keeps the order of the search, to compare.</param>
    public static AnswerService Create(
        ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant, IChatClient model, bool rerank = true)
    {
        var search = new SearchService(qdrant, new Embedder(settings), rules);
        var reranker = rerank ? new CrossEncoderReranker(RerankerModel.Load(paths.RerankerModel)) : null;
        return new AnswerService(new AnswerPipeline(search, new QueryPlanner(model, rules), reranker, new ContextCompressor(model)), model);
    }
}
