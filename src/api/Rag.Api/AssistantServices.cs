using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Qdrant.Client;
using Rag.Api.Agent;
using Rag.Api.Chats;
using Rag.Api.Data;
using Rag.Api.Users;
using Rag.Api.Weather;
using Rag.Core.Answering;
using Rag.Core.Caching;
using Rag.Core.Configuration;
using Rag.Core.Context;
using Rag.Core.Guardrails;
using Rag.Core.Models;

namespace Rag.Api;

/// <summary>Registers everything that the endpoints need. Tests replace what would call an outside service.</summary>
internal static class AssistantServices
{
    public static void AddAssistant(this IServiceCollection services)
    {
        // Settings and models. All of them are created once and can be used by many requests at the same time.
        services.AddSingleton(_ => ProjectPaths.Find());
        services.AddSingleton(provider => Settings.Load(provider.GetRequiredService<ProjectPaths>().EnvFile));
        services.AddSingleton(_ => FolderRules.Load(Path.Combine(AppContext.BaseDirectory, "folders.json")));
        services.AddSingleton(provider => ChatClientFactory.Create(provider.GetRequiredService<Settings>()));
        services.AddSingleton(provider => provider.GetRequiredService<Settings>() is var settings ? new QdrantClient(settings.QdrantHost, settings.QdrantPort) : null!);
        // Waiting is fine here: it runs once at the start, for at most some seconds.
        services.AddSingleton(provider => RedisSemanticCache.ConnectAsync(provider.GetRequiredService<Settings>()).GetAwaiter().GetResult());
        services.AddSingleton(CreatePipeline);
        services.AddSingleton<HistorySummarizer>();

        // Users and chats
        services.AddDbContextFactory<AssistantDbContext>((provider, options) =>
            options.UseSqlServer(AssistantDatabase.ConnectionString(provider.GetRequiredService<Settings>())));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<UserStore>();
        services.AddSingleton<ChatStore>();
        services.AddSingleton<ChatLocks>();
        services.AddSingleton<ChatService>();

        // Agent
        services.AddSingleton<AgentFactory>();
        services.AddSingleton<ChatSessions>();
        services.AddHttpClient<IWeatherService, OpenMeteoClient>().AddResilienceHandler("weather", pipeline => pipeline
            .AddRetry(new HttpRetryStrategyOptions { MaxRetryAttempts = 2, Delay = TimeSpan.FromMilliseconds(300), BackoffType = DelayBackoffType.Exponential })
            .AddTimeout(TimeSpan.FromSeconds(5)));
    }

    private static AnswerPipeline CreatePipeline(IServiceProvider provider)
    {
        var settings = provider.GetRequiredService<Settings>();
        var (rules, qdrant, model) = (provider.GetRequiredService<FolderRules>(), provider.GetRequiredService<QdrantClient>(), provider.GetRequiredService<IChatClient>());
        var guard = ChatClientFactory.CreateGuard(settings);
        return AnswerPipelineFactory.Create(
            provider.GetRequiredService<ProjectPaths>(), settings, rules, qdrant, model,
            input: new InputGuard(guard, hasTools: true), output: new OutputGuard(guard),
            cache: AnswerPipelineFactory.CreateCache(settings, rules, qdrant, model, provider.GetRequiredService<RedisSemanticCache>()),
            web: AnswerPipelineFactory.CreateWebSearch(settings), hasTools: true);
    }
}
