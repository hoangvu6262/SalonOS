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
        await Reject($"INSERT INTO branch_booking_settings(organization_id,branch_id) VALUES ('{s.OrganizationId}','{other.BranchAId}')",
            PostgresErrorCodes.ForeignKeyViolation);
        var source = Guid.NewGuid();
        var foreignSource = Guid.NewGuid();
        var foreignEmployee = Guid.NewGuid();
        var member = await other.AddDirectoryMemberAsync(true);
        await using var setup = new NpgsqlCommand($"""
            INSERT INTO customer_sources (organization_id,id,name,note,percentage,fixed_fee)
            VALUES ('{s.OrganizationId}','{source}','Test {source}','',0,0);
            INSERT INTO customer_sources (organization_id,id,name,note,percentage,fixed_fee)
            VALUES ('{other.OrganizationId}','{foreignSource}','Foreign','',0,0);
            INSERT INTO employees (organization_id,id,member_id,employee_code,full_name,phone,start_date)
            VALUES ('{other.OrganizationId}','{foreignEmployee}','{member.MemberId}','EMP','Other','','2026-01-01');
            INSERT INTO gmail_booking_sources (organization_id,connection_id,provider,customer_source_id)
            VALUES ('{s.OrganizationId}','{id}','salon_board','{source}');
            """, db, tx);
        await setup.ExecuteNonQueryAsync();
        await Reject($"UPDATE gmail_booking_sources SET customer_source_id='{foreignSource}' WHERE organization_id='{s.OrganizationId}'",
            PostgresErrorCodes.ForeignKeyViolation);
        await Reject($"INSERT INTO gmail_staff_aliases VALUES ('{s.OrganizationId}','{id}','salon_board','{foreignEmployee}','A','A')",
            PostgresErrorCodes.ForeignKeyViolation);
        string Mapping(Guid branch) => $"""
            INSERT INTO gmail_branch_mappings (organization_id,connection_id,provider,id,branch_id,store_id)
            VALUES ('{s.OrganizationId}','{id}','salon_board',gen_random_uuid(),'{branch}','001')
            """;
        await Reject(Mapping(other.BranchAId), PostgresErrorCodes.ForeignKeyViolation);
        await using var valid = new NpgsqlCommand(Mapping(s.BranchAId), db, tx);
        await valid.ExecuteNonQueryAsync();
        await Reject(Mapping(s.BranchBId), PostgresErrorCodes.UniqueViolation);
        var run = $"INSERT INTO gmail_sync_runs (organization_id,connection_id,id) VALUES ('{s.OrganizationId}','{id}',gen_random_uuid())";
        await using var queue = new NpgsqlCommand(run, db, tx);
        await queue.ExecuteNonQueryAsync();
        await Reject(run, PostgresErrorCodes.UniqueViolation);
    }
}
