namespace SalonOS.Api.Contracts.Authorization;

public sealed record TargetBranchResponse(Guid Id, string Name);
public sealed record AssignmentOptionResponse(Guid MemberId, string Email, IReadOnlyList<TargetBranchResponse> Branches);
