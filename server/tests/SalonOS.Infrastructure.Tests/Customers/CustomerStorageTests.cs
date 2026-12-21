using Npgsql;
using SalonOS.Infrastructure.Tests.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Customers;

public sealed class CustomerStorageTests
{
    [PostgresFact]
    public async Task ContactKeysAreBranchScopedAndReferencesStayWithinTenant()
    {
        await using var a = await AuthorizationScenario.CreateAsync();
        await using var b = await AuthorizationScenario.CreateAsync();
        await using var db = new NpgsqlConnection(PostgresFactAttribute.ConnectionString);
        await db.OpenAsync();
        await using var tx = await db.BeginTransactionAsync();

        async Task Insert(Guid branch, string? phone, string? email, string? expected = null)
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO customers (organization_id,branch_id,id,full_name,phone,email)
                VALUES ($1,$2,gen_random_uuid(),'Alex',$3,$4)
                """, db, tx);
            cmd.Parameters.AddWithValue(a.OrganizationId);
            cmd.Parameters.AddWithValue(branch);
            cmd.Parameters.AddWithValue((object?)phone ?? DBNull.Value);
            cmd.Parameters.AddWithValue((object?)email ?? DBNull.Value);
            if (expected is null) await cmd.ExecuteNonQueryAsync();
            else
            {
                await tx.SaveAsync("invalid");
                var error = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
                Assert.Equal(expected, error.SqlState);
                await tx.RollbackAsync("invalid");
            }
        }

        await Insert(a.BranchAId, "090-123", "A@example.org");
        await Insert(a.BranchBId, "090123", "a@example.org");
        await Insert(a.BranchAId, "090123", null, PostgresErrorCodes.UniqueViolation);
        await Insert(a.BranchAId, null, "a@example.org", PostgresErrorCodes.UniqueViolation);
        await Insert(a.BranchAId, null, null, PostgresErrorCodes.CheckViolation);
        await Insert(b.BranchAId, "111", null, PostgresErrorCodes.ForeignKeyViolation);
    }
}
