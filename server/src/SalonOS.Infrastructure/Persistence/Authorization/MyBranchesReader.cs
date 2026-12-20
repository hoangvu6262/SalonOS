using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Abstractions.Authorization;

namespace SalonOS.Infrastructure.Persistence.Authorization;

public sealed class MyBranchesReader(SalonOSDbContext db, TimeProvider clock) : IMyBranchesReader
{
    public async Task<IReadOnlyList<MemberBranch>> ReadAsync(Guid organizationId, Guid memberId, CancellationToken ct)
    {
        var effectiveOn = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var directoryBranches =
            from link in db.BranchMembers.AsNoTracking()
            join branch in db.Branches on new { link.OrganizationId, link.BranchId }
                equals new { branch.OrganizationId, BranchId = branch.Id }
            where link.OrganizationId == organizationId && link.MemberId == memberId
            select new { branch.Id, branch.Name, branch.TimeZone };
        var employeeBranches =
            from employee in db.Employees.AsNoTracking()
            join assignment in db.EmployeeBranchAssignments.AsNoTracking()
                on new { employee.OrganizationId, EmployeeId = employee.Id }
                equals new { assignment.OrganizationId, assignment.EmployeeId }
            join branch in db.Branches.AsNoTracking()
                on new { assignment.OrganizationId, assignment.BranchId }
                equals new { branch.OrganizationId, BranchId = branch.Id }
            where employee.OrganizationId == organizationId && employee.MemberId == memberId &&
                  assignment.EffectiveFrom <= effectiveOn &&
                  (assignment.EffectiveTo == null || assignment.EffectiveTo >= effectiveOn)
            select new { branch.Id, branch.Name, branch.TimeZone };
        return await directoryBranches.Union(employeeBranches)
            .OrderBy(branch => branch.Name).ThenBy(branch => branch.Id)
            .Select(branch => new MemberBranch(branch.Id, branch.Name, branch.TimeZone)).ToListAsync(ct);
    }
}
