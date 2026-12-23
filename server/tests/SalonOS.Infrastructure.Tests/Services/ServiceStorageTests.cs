using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SalonOS.Infrastructure.Tests.Authorization;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Persistence.Entities.Availability;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Services;

public sealed class ServiceStorageTests
{
    [PostgresFact]
    public async Task RejectsOverlapsAndCrossBranchMappings()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var member = await s.AddDirectoryMemberAsync(true);
        await using var tx = await db.Database.BeginTransactionAsync();
        var org = s.OrganizationId;
        var branch = s.BranchAId;
        var employee = Guid.NewGuid();
        db.Employees.Add(new(org, employee, member.MemberId, "EMP", "Linh", "", new(2025, 1, 1), null, 1));
        EmployeeWorkingHoursEntity Period(int start, int end) => new()
        {
            OrganizationId = org, BranchId = branch, EmployeeId = employee, Weekday = 1, StartMinute = start, EndMinute = end
        };
        db.EmployeeWorkingHours.AddRange(Period(540, 600), Period(600, 660));
        await db.SaveChangesAsync();
        db.EmployeeWorkingHours.Add(Period(550, 570));
        var overlap = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(PostgresErrorCodes.ExclusionViolation, Assert.IsType<PostgresException>(overlap.InnerException).SqlState);
        db.ChangeTracker.Clear();
        var service = Guid.NewGuid();
        db.Services.Add(new() { OrganizationId = org, Id = service, Name = "Gel", Code = "GEL", IsActive = true });
        db.BranchServices.Add(new() { OrganizationId = org, BranchId = branch, ServiceId = service, Enabled = true });
        await db.SaveChangesAsync();
        db.EmployeeServices.Add(new() { OrganizationId = org, BranchId = s.BranchBId, ServiceId = service, EmployeeId = employee });
        var foreign = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, Assert.IsType<PostgresException>(foreign.InnerException).SqlState);
    }
}
