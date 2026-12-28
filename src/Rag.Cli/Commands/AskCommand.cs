using Qdrant.Client;
using Rag.Core.Answering;
using Rag.Core.Configuration;
using Rag.Core.Search;

namespace Rag.Cli.Commands;

/// <summary>Answers a question and shows every step.</summary>
internal static class AskCommand
{
    public static async Task<int> RunAsync(Settings settings, FolderRules rules, QdrantClient qdrant, AskOptions options)
    {
        var user = SimulatedUsers.Get(options.User);
        await qdrant.HealthAsync();
        var service = AnswerServiceFactory.Create(settings, rules, qdrant);

        // Ctrl+C stops the running call instead of the whole process.
        using var stop = new CancellationTokenSource();
        Console.CancelKeyPress += (_, pressed) => { pressed.Cancel = true; stop.Cancel(); };

        Console.WriteLine($"User:     {user.Name}");
        Console.WriteLine($"Question: {options.Question}\n\nSteps");
        try
        {
            var answer = await service.AskAsync(
                user, new SearchRequest(options.Question, Product: options.Product, Category: options.Category),
                new ConsoleProgress(), options.ShowPrompt ? ShowPrompt : null, stop.Token);
            Show(answer);
            return 0;
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            Console.WriteLine("\nCancelled.");
            return 1;
        }
    }

    private static void ShowPrompt(PreparedAnswer prepared)
    {
        foreach (var message in prepared.Prompt)
            Console.WriteLine($"\n===== Prompt: {message.Role} =====\n{message.Text}");
        if (prepared.Prompt.Count > 0)
            Console.WriteLine("\n===== End of the prompt =====\n");
    }

    private static void Show(Answer answer)
    {
        Console.WriteLine($"\nAnswer\n  {answer.Text.ReplaceLineEndings("\n  ")}");
        if (answer.Sources.Count == 0)
            return;

        Console.WriteLine("\nSources");
        foreach (var source in answer.Sources)
            Console.WriteLine($"  [{source.Number}] {source.Chunk.Title}, page {source.Chunk.Page}, {source.Chunk.Section}");
    }

    /// <summary>Prints each step at once. The Progress class of .NET may print them late and in another order.</summary>
    private sealed class ConsoleProgress : IProgress<PipelineStep>
    {
        public void Report(PipelineStep step) =>
            Console.WriteLine($"  {step.Name,-12}{step.Time.TotalSeconds,5:0.0} s  {step.Detail}");
    }
}
