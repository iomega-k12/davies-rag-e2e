using Microsoft.Extensions.AI;
using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Search;

namespace Rag.Cli.Commands;

/// <summary>Answers a question and prints every step. Ctrl+C stops the question instead of the whole program.</summary>
internal sealed class QuestionRunner(AnswerService service, UserAccess user, AskOptions options)
{
    /// <returns>Null if it was cancelled.</returns>
    public async Task<Answer?> AskAsync(string question, IReadOnlyList<ChatMessage> history)
    {
        using var stop = new CancellationTokenSource();
        void Stop(object? sender, ConsoleCancelEventArgs pressed)
        {
            pressed.Cancel = true;
            stop.Cancel();
        }

        Console.CancelKeyPress += Stop;
        try
        {
            Console.WriteLine("\nSteps");
            var answer = await service.AskAsync(
                user, new SearchRequest(question, Product: options.Product, Category: options.Category), history,
                new ConsoleProgress(), ShowDetails, stop.Token);
            Show(answer);
            return answer;
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            Console.WriteLine("\nCancelled.");
            return null;
        }
        finally
        {
            Console.CancelKeyPress -= Stop;
        }
    }

    private void ShowDetails(PreparedAnswer prepared)
    {
        if (options.ShowRanking)
            ShowRanking(prepared);
        if (options.ShowPrompt)
            ShowPrompt(prepared);
    }

    private static void ShowRanking(PreparedAnswer prepared)
    {
        Console.WriteLine("\n  Now  Before  Score");
        foreach (var (index, (before, chunk)) in prepared.Ranking.Take(10).Index())
            Console.WriteLine($"  {index + 1,3}{before,8}{chunk.Score,7:0.0}  {chunk.Title}, page {chunk.Page}, {chunk.Section}");
        if (prepared.Ranking.Count == 0)
            Console.WriteLine("  Nothing was reranked.");
        Console.WriteLine();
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

        Console.WriteLine(answer.Answered ? "\nSources" : "\nClosest sources, to read yourself");
        foreach (var source in answer.Sources)
        {
            Console.WriteLine($"  [{source.Number}] {source.Chunk.Title}, {(source.Chunk.IsFromDatabase ? "" : source.Chunk.IsFromWeb ? "online, " : $"page {source.Chunk.Page}, ")}{source.Chunk.Section}");
            if (source.Chunk.Url is { } url)
                Console.WriteLine($"      {url}");
            if (source.Chunk.Sql is { } sql)
                Console.WriteLine($"      {sql.ReplaceLineEndings("\n      ")}");
        }
    }

    /// <summary>Prints each step at once. The Progress class of .NET may print them late and in another order.</summary>
    private sealed class ConsoleProgress : IProgress<PipelineStep>
    {
        public void Report(PipelineStep step) =>
            Console.WriteLine($"  {step.Name,-12}{step.Time.TotalSeconds,5:0.0} s  {step.Detail}");
    }
}
