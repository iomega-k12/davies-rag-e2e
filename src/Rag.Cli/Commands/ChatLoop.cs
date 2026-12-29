using Rag.Core.Answering;

namespace Rag.Cli.Commands;

/// <summary>Asks for one question after another. Follow-up questions such as "What about travel?" work here.</summary>
internal static class ChatLoop
{
    public static async Task<int> RunAsync(QuestionRunner runner, Conversation chat)
    {
        Console.WriteLine("\nAsk a question. An empty line ends the chat. The chat isn't saved.");
        while (true)
        {
            Console.Write("\n> ");
            if (Console.ReadLine()?.Trim() is not { Length: > 0 } question)
                return 0;

            try
            {
                // A stopped question isn't kept. In the chat, an attack would be read again with every question.
                if (await runner.AskAsync(question, chat.Messages) is { IsStopped: false } answer)
                    await chat.AddAsync(question, answer);
            }
            catch (Exception ex) when (ErrorMessages.For(ex) is { } message)
            {
                // One failed question shouldn't end the chat.
                Console.Error.WriteLine($"\nFailed: {message}");
            }
        }
    }
}
