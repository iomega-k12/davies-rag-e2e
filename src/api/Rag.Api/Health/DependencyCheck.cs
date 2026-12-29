using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Rag.Api.Health;

internal sealed class DependencyCheck(Func<CancellationToken, Task> ping) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await ping(cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception)
        {
            return new HealthCheckResult(context.Registration.FailureStatus);
        }
    }
}
