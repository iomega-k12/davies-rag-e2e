using Rag.Core.Answering;

namespace Rag.Cli.Commands;

/// <summary>Asks for one question after another. Follow-up questions such as "What about travel?" work here.</summary>
internal static class ChatLoop
{
    public static async Task<int> RunAsync(QuestionRunner runner)
    {
        Console.WriteLine("\nAsk a question. An empty line ends the chat. The chat isn't saved.");
        var chat = new Conversation();
        while (true)
        {
            Console.Write("\n> ");
            if (Console.ReadLine()?.Trim() is not { Length: > 0 } question)
                return 0;

            try
            {
                if (await runner.AskAsync(question, chat.Messages) is { } answer)
                    chat.Add(question, answer);
            }
            catch (Exception ex) when (ErrorMessages.For(ex) is { } message)
            {
                // One failed question shouldn't end the chat.
                Console.Error.WriteLine($"\nFailed: {message}");
            }
        }
    }
}
