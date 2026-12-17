namespace SalonOS.Application.Abstractions.Authorization;

public sealed record MemberBranch(Guid Id, string Name, string TimeZone);
public interface IMyBranchesReader
{
    Task<IReadOnlyList<MemberBranch>> ReadAsync(Guid organizationId, Guid memberId, CancellationToken ct);
}
