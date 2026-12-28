using Qdrant.Client;
using Rag.Core.Configuration;

namespace Rag.Cli.Commands;

/// <summary>Answers one question, or starts a chat if there is none.</summary>
internal static class AskCommand
{
    public static async Task<int> RunAsync(Settings settings, FolderRules rules, QdrantClient qdrant, AskOptions options)
    {
        var user = SimulatedUsers.Get(options.User);
        await qdrant.HealthAsync();
        var runner = new QuestionRunner(AnswerServiceFactory.Create(settings, rules, qdrant), user, options);

        Console.WriteLine($"User:     {user.Name}");
        if (options.Question.Length == 0)
            return await ChatLoop.RunAsync(runner);

        Console.WriteLine($"Question: {options.Question}");
        return await runner.AskAsync(options.Question, []) is null ? 1 : 0;
    }
}
