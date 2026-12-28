using System.ClientModel.Primitives;
using OpenAI;
using Rag.Core.Configuration;

namespace Rag.Core.Models;

/// <summary>How long to wait for Azure, and how often to try again. This is the only place that decides it.</summary>
/// <remarks>
/// The OpenAI package tries again by itself when Azure is too busy (429) or has a problem (5xx).
/// It waits longer each time, or as long as Azure asks. A wrong key or name isn't tried again.
/// </remarks>
internal static class AzureClientOptions
{
    /// <summary>After the first attempt, so there are 4 in total.</summary>
    internal const int MoreAttempts = 3;

    /// <summary>For each attempt.</summary>
    private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(60);

    /// <param name="transport">Only for tests: answers instead of Azure.</param>
    public static OpenAIClientOptions Create(Settings settings, PipelineTransport? transport = null)
    {
        var options = new OpenAIClientOptions
        {
            Endpoint = settings.Endpoint,
            NetworkTimeout = TimeLimit,
            RetryPolicy = new ClientRetryPolicy(MoreAttempts),
        };
        if (transport is not null)
            options.Transport = transport;
        return options;
    }
}
