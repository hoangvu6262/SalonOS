using System.Security.Claims;
using SalonOS.Application.RoleAssignments.ListRoleAssignmentOptions;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Contracts.Authorization;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Errors;
using SalonOS.Application.RoleAssignments.AssignRole;
using SalonOS.Application.RoleAssignments.ListAssignments;
using SalonOS.Application.RoleAssignments.RemoveAssignment;

namespace SalonOS.Api.Controllers.V1;

[ApiController]
[Route("api/v1/organizations/{organizationId:guid}")]
public sealed class RoleAssignmentsController(
    ListAssignmentsHandler listAssignments,
    AssignRoleHandler assignRole,
    RemoveAssignmentHandler removeAssignment) : ControllerBase
{
    [HttpGet("role-assignments")]
    public async Task<ActionResult<ApiResponseDto<IReadOnlyList<RoleAssignmentResponseDto>>>> List(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var result = await listAssignments.HandleAsync(AccountId(), organizationId, cancellationToken);
        return this.ToActionResult(result.Map<IReadOnlyList<RoleAssignmentResponseDto>>(items =>
            items.Select(RoleAssignmentResponseDto.From).ToArray()));
    }

    [HttpPut("members/{memberId:guid}/role-assignment")]
    public async Task<ActionResult<ApiResponseDto<RoleAssignmentResponseDto>>> Assign(
        Guid organizationId,
        Guid memberId,
        AssignRoleRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await assignRole.HandleAsync(new(
            AccountId(), organizationId, memberId, request.RoleId, request.BranchId,
            request.ExpectedVersion, HttpContext.TraceIdentifier), cancellationToken);
        return this.ToActionResult(result.Map(RoleAssignmentResponseDto.From));
    }

    [HttpDelete("role-assignments/{assignmentId:guid}")]
    public async Task<ActionResult<ApiResponseDto<RoleAssignmentResponseDto>>> Remove(
        Guid organizationId,
        Guid assignmentId,
        [FromQuery] long expectedVersion,
        CancellationToken cancellationToken)
    {
        var result = await removeAssignment.HandleAsync(new(
            AccountId(), organizationId, assignmentId, expectedVersion,
            HttpContext.TraceIdentifier), cancellationToken);
        return this.ToActionResult(result.Map(RoleAssignmentResponseDto.From));
    }

    [HttpGet("role-assignment-options")]
    public async Task<ActionResult<ApiResponseDto<IReadOnlyList<AssignmentOptionResponseDto>>>> RoleAssignmentOptions(
        Guid organizationId, [FromServices] ListRoleAssignmentOptionsHandler handler, CancellationToken ct)
    {
        var actor = AccountId();
        var result = await handler.HandleAsync(actor, organizationId, ct);
        return this.ToActionResult(result.Map<IReadOnlyList<AssignmentOptionResponseDto>>(items =>
            items.Select(x => new AssignmentOptionResponseDto(x.MemberId, x.Email,
                x.Branches.Select(b => new TargetBranchResponseDto(b.Id, b.Name)).ToArray())).ToArray()));
    }

    private Guid AccountId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
