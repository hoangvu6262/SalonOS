using Npgsql;
using SalonOS.Infrastructure.Tests.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Gmail;

[Collection("Gmail queue")]
public class GmailStorageTests
{
    [PostgresFact]
    public async Task RejectsForeignBranchAndDuplicateRuns()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var other = await AuthorizationScenario.CreateAsync();
        await using var db = new NpgsqlConnection(PostgresFactAttribute.ConnectionString);
        await db.OpenAsync();
        await using var tx = await db.BeginTransactionAsync();
        var id = Guid.NewGuid();
        string Inbox(Guid branch) => $"INSERT INTO gmail_connections (organization_id,id,branch_id,start_date,status) VALUES ('{s.OrganizationId}','{id}','{branch}',current_date,'Authorizing')";
        async Task Reject(string sql, string code)
        {
            await tx.SaveAsync("attempt");
            await using var command = new NpgsqlCommand(sql, db, tx);
            Assert.Equal(code, (await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync())).SqlState);
            await tx.RollbackAsync("attempt");
        }
        await Reject(Inbox(other.BranchAId), PostgresErrorCodes.ForeignKeyViolation);
        await using var insert = new NpgsqlCommand(Inbox(s.BranchAId), db, tx);
        await insert.ExecuteNonQueryAsync();
        var run = $"INSERT INTO gmail_sync_runs (organization_id,connection_id,id) VALUES ('{s.OrganizationId}','{id}',gen_random_uuid())";
        await using var queue = new NpgsqlCommand(run, db, tx);
        await queue.ExecuteNonQueryAsync();
        await Reject(run, PostgresErrorCodes.UniqueViolation);
    }
}
