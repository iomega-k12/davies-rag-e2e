using System.ClientModel;
using OpenAI;
using OpenAI.Chat;
using Rag.Core.Configuration;

namespace Rag.Core.Generation;

public sealed class AzureTextGenerator(Settings settings) : ITextGenerator
{
    private readonly ChatClient _client = new(
        settings.ChatDeployment,
        new ApiKeyCredential(settings.ApiKey),
        new OpenAIClientOptions { Endpoint = settings.Endpoint });

    public async Task<string> GenerateAsync(string instructions, string request)
    {
        ChatCompletion completion = await _client.CompleteChatAsync(
            new SystemChatMessage(instructions),
            new UserChatMessage(request));

        return completion.FinishReason == ChatFinishReason.Stop
            ? string.Concat(completion.Content.Select(part => part.Text))
            : throw new RagException($"The model stopped early ({completion.FinishReason}). Run generate again to continue.");
    }
}
