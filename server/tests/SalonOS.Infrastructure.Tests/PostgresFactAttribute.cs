using Xunit;

namespace SalonOS.Infrastructure.Tests;

internal sealed class PostgresFactAttribute : FactAttribute
{
    private const string Variable = "SALONOS_TEST_CONNECTION";
    internal static string? ConnectionString => Environment.GetEnvironmentVariable(Variable);

    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            Skip = $"Set {Variable} to run against a migrated test database.";
    }
}
