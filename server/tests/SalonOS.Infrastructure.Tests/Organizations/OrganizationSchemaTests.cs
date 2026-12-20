using Npgsql;
using Microsoft.EntityFrameworkCore;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Domain.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Organizations;

public sealed class OrganizationSchemaTests
{
    [Fact]
    public void AuthorizationModelBuildsWithAllMappedEntities()
    {
        using var db = new SalonOSDbContext(new DbContextOptionsBuilder<SalonOSDbContext>()
            .UseNpgsql("Host=localhost;Database=unused;Username=unused;Password=unused").Options);

        Assert.NotNull(db.Model.FindEntityType("SalonOS.Infrastructure.Persistence.Entities.Authorization.RoleEntity"));
        Assert.NotNull(db.Model.FindEntityType("SalonOS.Infrastructure.Persistence.Entities.Authorization.RoleAssignmentEntity"));
        Assert.NotNull(db.Model.FindEntityType("SalonOS.Infrastructure.Persistence.Entities.Authorization.PermissionAuditEventEntity"));
    }

    [PostgresFact]
    public async Task OrganizationTablesExistAfterMigration()
    {
        await using var connection = new NpgsqlConnection(PostgresFactAttribute.ConnectionString);
        await connection.OpenAsync();
        foreach (var table in new[]
        {
            "organizations", "branches", "accounts", "organization_members", "branch_members",
            "features", "permissions", "organization_features", "roles", "role_permissions",
            "role_assignments", "permission_audit_events", "organization_employee_counters",
            "employees", "employee_branch_assignments", "employee_compensation_assignments",
            "employee_invitations"
        })
        {
            await using var command = new NpgsqlCommand("SELECT to_regclass(@table) IS NOT NULL", connection);
            command.Parameters.AddWithValue("table", $"public.{table}");
            Assert.True((bool)(await command.ExecuteScalarAsync())!, $"Missing public.{table}");
        }
        await using var permissions = new NpgsqlCommand("""
            SELECT count(*) FROM public.permissions
            WHERE code IN (@view, @edit)
            """, connection);
        permissions.Parameters.AddWithValue("view", PermissionCodes.EmployeesViewCompensation);
        permissions.Parameters.AddWithValue("edit", PermissionCodes.EmployeesEditCompensation);
        Assert.Equal(2L, (long)(await permissions.ExecuteScalarAsync())!);
    }

    [PostgresFact]
    public async Task BootstrapAdministratorColumnIsRemovedAfterAuthorizationBackfill()
    {
        await using var connection = new NpgsqlConnection(PostgresFactAttribute.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("""
            SELECT NOT EXISTS (
                SELECT 1 FROM information_schema.columns
                WHERE table_schema = 'public' AND table_name = 'organization_members'
                  AND column_name = 'is_initial_administrator'
            )
            """, connection);
        Assert.True((bool)(await command.ExecuteScalarAsync())!);
    }
}
