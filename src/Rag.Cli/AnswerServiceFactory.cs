using Qdrant.Client;
using Rag.Core.Answering;
using Rag.Core.Configuration;
using Rag.Core.Embeddings;
using Rag.Core.Models;
using Rag.Core.Routing;
using Rag.Core.Search;

namespace Rag.Cli;

/// <summary>Builds the answer service the same way for one question and for measuring.</summary>
internal static class AnswerServiceFactory
{
    public static AnswerService Create(Settings settings, FolderRules rules, QdrantClient qdrant)
    {
        var model = ChatClientFactory.Create(settings);
        var search = new SearchService(qdrant, new Embedder(settings), rules);
        return new AnswerService(new AnswerPipeline(search, new QueryPlanner(model, rules)), model);
    }
}
