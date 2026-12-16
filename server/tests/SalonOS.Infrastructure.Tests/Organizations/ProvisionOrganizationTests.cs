using Microsoft.EntityFrameworkCore;
using Npgsql;
using SalonOS.Application.Organizations.ProvisionOrganization;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Persistence.Organizations;
using SalonOS.Domain.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Organizations;

public sealed class ProvisionOrganizationTests
{
    private static SalonOSDbContext OpenContext() => new(
        new DbContextOptionsBuilder<SalonOSDbContext>()
            .UseNpgsql(PostgresFactAttribute.ConnectionString).Options);

    private static Task<ProvisionOrganizationResult> ProvisionAsync(
        SalonOSDbContext db, Guid id, string email, string zone = "Asia/Tokyo") =>
        new ProvisionOrganizationHandler(new OrganizationProvisioningStore(db))
            .HandleAsync(new(id, $"Salon {id}", "Main", zone, email), CancellationToken.None);

    [PostgresFact]
    public async Task SameNameAndAccountHaveIndependentBranchesAndMemberships()
    {
        await using var db = OpenContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var email = $"{Guid.NewGuid()}@example.com";
        var a = await ProvisionAsync(db, Guid.NewGuid(), email);
        var b = await ProvisionAsync(db, Guid.NewGuid(), email.ToUpperInvariant(), "Asia/Ho_Chi_Minh");
        db.ChangeTracker.Clear();

        Assert.Equal(a.AccountId, b.AccountId);
        Assert.NotEqual(a.MemberId, b.MemberId);
        Assert.NotEqual(a.BranchId, b.BranchId);
        var first = await db.Branches.SingleAsync(x => x.OrganizationId == a.OrganizationId);
        var second = await db.Branches.SingleAsync(x => x.OrganizationId == b.OrganizationId);
        Assert.Equal("Main", first.Name);
        Assert.Equal(first.Name, second.Name);
        Assert.Equal("Asia/Tokyo", first.TimeZone);
        Assert.Equal("Asia/Ho_Chi_Minh", second.TimeZone);
        Assert.Null(await db.Branches.FindAsync(a.OrganizationId, b.BranchId));

        var member = await db.OrganizationMembers.SingleAsync(x => x.OrganizationId == a.OrganizationId);
        Assert.True(member.IsActive);
        Assert.Equal(a.AccountId, member.AccountId);
        Assert.NotNull(await db.BranchMembers.FindAsync(a.OrganizationId, a.BranchId, a.MemberId));
        var ceo = await db.Roles.SingleAsync(x =>
            x.OrganizationId == a.OrganizationId && x.TemplateCode == RoleTemplateCodes.Ceo);
        var assignment = await db.RoleAssignments.SingleAsync(x =>
            x.OrganizationId == a.OrganizationId && x.MemberId == a.MemberId && x.BranchId == null);
        Assert.Equal(ceo.Id, assignment.RoleId);
        Assert.Equal(FeatureCodes.AllToggleable.Count,
            await db.OrganizationFeatures.CountAsync(x => x.OrganizationId == a.OrganizationId));
    }

    [PostgresFact]
    public async Task AdditionalBranchDoesNotGrantAutomaticMembership()
    {
        await using var db = OpenContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var a = await ProvisionAsync(db, Guid.NewGuid(), $"{Guid.NewGuid()}@example.com", "UTC");
        var secondId = Guid.NewGuid();
        db.Branches.Add(new(a.OrganizationId, secondId, "Second", "Asia/Tokyo"));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        Assert.Equal(2, await db.Branches.CountAsync(x => x.OrganizationId == a.OrganizationId));
        Assert.Null(await db.BranchMembers.FindAsync(a.OrganizationId, secondId, a.MemberId));
    }

    [PostgresFact]
    public async Task DatabaseRejectsCrossOrganizationMembershipOnEitherSide()
    {
        await using var db = OpenContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var a = await ProvisionAsync(db, Guid.NewGuid(), $"{Guid.NewGuid()}@example.com");
        var b = await ProvisionAsync(db, Guid.NewGuid(), $"{Guid.NewGuid()}@example.com");

        foreach (var organization in new[] { a.OrganizationId, b.OrganizationId })
        {
            await transaction.CreateSavepointAsync("before_link");
            var error = await Assert.ThrowsAsync<PostgresException>(() =>
                db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO branch_members (organization_id, branch_id, member_id)
                    VALUES ({organization}, {a.BranchId}, {b.MemberId})
                    """));
            Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, error.SqlState);
            await transaction.RollbackToSavepointAsync("before_link");
        }
    }

    [PostgresFact]
    public async Task InvalidTimeZoneCannotBypassApplicationValidation()
    {
        await using var db = OpenContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var a = await ProvisionAsync(db, Guid.NewGuid(), $"{Guid.NewGuid()}@example.com");
        var error = await Assert.ThrowsAsync<PostgresException>(() =>
            db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE branches SET time_zone = 'Unknown/City' WHERE organization_id = {a.OrganizationId}
                """));
        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
    }

    [PostgresFact]
    public async Task DuplicateProvisioningCannotReplaceAdministratorOrLeaveAnotherAccount()
    {
        await using var db = OpenContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var a = await ProvisionAsync(db, Guid.NewGuid(), $"{Guid.NewGuid()}@example.com");
        db.ChangeTracker.Clear();
        var other = $"{Guid.NewGuid()}@example.com";

        await Assert.ThrowsAsync<OrganizationAlreadyExistsException>(() =>
            ProvisionAsync(db, a.OrganizationId, other));

        Assert.False(await db.Accounts.AnyAsync(x => x.Email == other));
        var member = await db.OrganizationMembers.SingleAsync(x => x.OrganizationId == a.OrganizationId);
        Assert.Equal(a.MemberId, member.Id);
    }
}
