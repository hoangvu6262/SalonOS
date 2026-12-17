using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Abstractions.Authorization;

namespace SalonOS.Infrastructure.Persistence.Authorization;

public sealed class MyBranchesReader(SalonOSDbContext db) : IMyBranchesReader
{
    public async Task<IReadOnlyList<MemberBranch>> ReadAsync(Guid organizationId, Guid memberId, CancellationToken ct)
        => await (
            from link in db.BranchMembers.AsNoTracking()
            join branch in db.Branches on new { link.OrganizationId, link.BranchId }
                equals new { branch.OrganizationId, BranchId = branch.Id }
            where link.OrganizationId == organizationId && link.MemberId == memberId
            orderby branch.Name, branch.Id
            select new MemberBranch(branch.Id, branch.Name, branch.TimeZone)).ToListAsync(ct);
}
