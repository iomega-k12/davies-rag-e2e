using System.ClientModel;
using System.ClientModel.Primitives;
using Microsoft.Extensions.AI;
using OpenAI.Chat;
using Rag.Core.Configuration;

namespace Rag.Core.Models;

/// <summary>Creates the model client. Everything else only knows IChatClient, so tests can use a fake.</summary>
public static class ChatClientFactory
{
    public static IChatClient Create(Settings settings) => Create(settings, transport: null);

    internal static IChatClient Create(Settings settings, PipelineTransport? transport) =>
        new ChatClient(
            settings.ChatDeployment,
            new ApiKeyCredential(settings.ApiKey),
            AzureClientOptions.Create(settings, transport)).AsIChatClient();
}
