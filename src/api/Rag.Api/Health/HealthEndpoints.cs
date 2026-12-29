using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Rag.Api.Health;

/// <summary>"Live" means that the program runs. "Ready" means that it can answer.</summary>
internal static class HealthEndpoints
{
    private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(3);

    public static void AddDependencyChecks(this IServiceCollection services)
    {
        services.AddSingleton<IDependencies, Dependencies>();
        services.AddHealthChecks()
            .Add(Check("sqlserver", HealthStatus.Unhealthy, (dependencies, cancel) => dependencies.PingSqlServerAsync(cancel)))
            .Add(Check("qdrant", HealthStatus.Unhealthy, (dependencies, cancel) => dependencies.PingQdrantAsync(cancel)))
            // Without the cache, answers are only slower.
            .Add(Check("redis", HealthStatus.Degraded, (dependencies, cancel) => dependencies.PingRedisAsync(cancel)));
    }

    public static void MapHealth(this IEndpointRouteBuilder app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false, ResponseWriter = WriteAsync });
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { ResponseWriter = WriteAsync });
    }

    private static HealthCheckRegistration Check(string name, HealthStatus whenDown, Func<IDependencies, CancellationToken, Task> ping) =>
        new(name, services => new DependencyCheck(cancel => ping(services.GetRequiredService<IDependencies>(), cancel)), whenDown, tags: null, TimeLimit);

    /// <summary>Only names and states. An error message could contain an address.</summary>
    private static Task WriteAsync(HttpContext http, HealthReport report) => http.Response.WriteAsJsonAsync(new
    {
        Status = Name(report.Status),
        Checks = report.Entries.ToDictionary(entry => entry.Key, entry => entry.Value.Status == HealthStatus.Healthy ? "up" : "down"),
    });

    private static string Name(HealthStatus status) => status.ToString().ToLowerInvariant();
}
