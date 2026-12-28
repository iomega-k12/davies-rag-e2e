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
                new ConsoleProgress(), options.ShowPrompt ? ShowPrompt : null, stop.Token);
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
