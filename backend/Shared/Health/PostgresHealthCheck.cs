using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace Shared.Health;

public sealed class PostgresHealthCheck(NpgsqlDataSource source) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken token = default)
    {
        await using var command = source.CreateCommand("SELECT 1");
        await command.ExecuteScalarAsync(token);
        return HealthCheckResult.Healthy();
    }
}
