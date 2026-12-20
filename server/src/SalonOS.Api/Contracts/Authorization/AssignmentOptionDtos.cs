namespace SalonOS.Api.Contracts.Authorization;

public sealed record TargetBranchResponseDto(Guid Id, string Name);
public sealed record AssignmentOptionResponseDto(Guid MemberId, string Email, IReadOnlyList<TargetBranchResponseDto> Branches);
