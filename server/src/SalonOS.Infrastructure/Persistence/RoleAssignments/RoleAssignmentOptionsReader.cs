using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Abstractions.RoleAssignments;

namespace SalonOS.Infrastructure.Persistence.RoleAssignments;

public sealed class RoleAssignmentOptionsReader(SalonOSDbContext db) : IRoleAssignmentOptionsReader
{
    public async Task<IReadOnlyList<AssignmentOption>> ReadAsync(Guid organizationId, CancellationToken ct)
        => await (
            from member in db.OrganizationMembers.AsNoTracking()
            join account in db.Accounts on member.AccountId equals account.Id
            where member.OrganizationId == organizationId && member.IsActive
            orderby account.Email, member.Id
            select new AssignmentOption(member.Id, account.Email, (
                from link in db.BranchMembers
                join branch in db.Branches on new { link.OrganizationId, link.BranchId }
                    equals new { branch.OrganizationId, BranchId = branch.Id }
                where link.OrganizationId == member.OrganizationId && link.MemberId == member.Id
                orderby branch.Name, branch.Id
                select new AssignmentBranch(branch.Id, branch.Name)).ToList())).ToListAsync(ct);
}
