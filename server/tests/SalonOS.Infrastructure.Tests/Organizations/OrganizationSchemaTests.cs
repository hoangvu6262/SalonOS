using Npgsql;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Organizations;

public sealed class OrganizationSchemaTests
{
    [PostgresFact]
    public async Task OrganizationTablesExistAfterMigration()
    {
        await using var connection = new NpgsqlConnection(PostgresFactAttribute.ConnectionString);
        await connection.OpenAsync();
        foreach (var table in new[] { "organizations", "branches", "accounts", "organization_members", "branch_members" })
        {
            await using var command = new NpgsqlCommand("SELECT to_regclass(@table) IS NOT NULL", connection);
            command.Parameters.AddWithValue("table", $"public.{table}");
            Assert.True((bool)(await command.ExecuteScalarAsync())!, $"Missing public.{table}");
        }
    }
}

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
