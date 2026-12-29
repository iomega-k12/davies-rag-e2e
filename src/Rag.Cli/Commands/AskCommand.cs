using Qdrant.Client;
using Rag.Core.Answering;
using Rag.Core.Caching;
using Rag.Core.Configuration;
using Rag.Core.Context;
using Rag.Core.Models;

namespace Rag.Cli.Commands;

/// <summary>Answers one question, or starts a chat if there is none.</summary>
internal static class AskCommand
{
    public static async Task<int> RunAsync(ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant, AskOptions options)
    {
        var user = SimulatedUsers.Get(options.User);
        await qdrant.HealthAsync();
        var model = ChatClientFactory.Create(settings);
        await using var cache = options.UsesCache ? await RedisSemanticCache.ConnectAsync(settings) : null;
        using var web = options.NoWeb ? null : AnswerPipelineFactory.CreateWebSearch(settings);
        var service = AnswerServiceFactory.Create(paths, settings, rules, qdrant, model, rerank: !options.NoRerank, options.TestDraft, cache, web: web);
        var runner = new QuestionRunner(service, user, options);

        Console.WriteLine($"User:     {user.Name}");
        if (options.Question.Length == 0)
            return await ChatLoop.RunAsync(runner, new Conversation(new HistorySummarizer(model)));

        Console.WriteLine($"Question: {options.Question}");
        return await runner.AskAsync(options.Question, []) is null ? 1 : 0;
    }
}
