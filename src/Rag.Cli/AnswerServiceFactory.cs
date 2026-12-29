using Microsoft.Extensions.AI;
using Qdrant.Client;
using Rag.Core.Answering;
using Rag.Core.Caching;
using Rag.Core.Configuration;
using Rag.Core.Guardrails;
using Rag.Core.Models;
using Rag.Core.StructuredData;
using Rag.Core.WebSearch;

namespace Rag.Cli;

/// <summary>Builds the answer service the same way for one question and for measuring.</summary>
internal static class AnswerServiceFactory
{
    /// <param name="testDraft">Checked in place of the first draft of the model.</param>
    /// <inheritdoc cref="AnswerPipelineFactory.Create"/>
    public static AnswerService Create(
        ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant, IChatClient model, bool rerank = true, string? testDraft = null,
        ISemanticCache? cache = null, ICustomerDatabase? database = null, IWebSearch? web = null)
    {
        var guard = ChatClientFactory.CreateGuard(settings);
        return new AnswerService(
            AnswerPipelineFactory.Create(paths, settings, rules, qdrant, model, rerank, new InputGuard(guard), new OutputGuard(guard),
                cache is null ? null : AnswerPipelineFactory.CreateCache(settings, rules, qdrant, model, cache), database, web),
            testDraft is null ? model : new TestDraftClient(model, testDraft));
    }
}
